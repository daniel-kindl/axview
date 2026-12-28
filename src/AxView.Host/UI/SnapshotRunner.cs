using System.Diagnostics;
using System.Globalization;
using System.Text;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

using AxView.Host.Catalog;
using AxView.Host.Rendering;
using AxView.Host.Startup;
using AxView.Protocol;

namespace AxView.Host.UI;

/// <summary>Runs the snapshot modes of the host. Writes PNG files without user interaction, and gives the exit reason.</summary>
/// <remarks>
/// <para>
/// <see cref="HostMode.Snapshot"/> writes one PNG of the file of the options, with the ViewModel of the options.
/// An unknown ViewModel gives <see cref="ExitReason.BadArguments"/> and no PNG.
/// </para>
/// <para>
/// <see cref="HostMode.SnapshotAll"/> writes one PNG for each AXAML file of the project and for the control gallery,
/// and a summary file. The PNG of <c>Views/Main.axaml</c> is <c>Views/Main.png</c> in the output folder.
/// The PNG of the <see cref="ControlGallery"/> is <c>axview-gallery.png</c> in the output folder.
/// The summary file <c>summary.txt</c> has one line per file, and a last line for the gallery, with tab-separated fields:
/// <code>
/// ok    Views/Main.axaml
/// FAIL  Views/Broken.axaml    The error text, on one line
/// skip  App.axaml    The app file has no view.
/// ok    (control gallery)
/// </code>
/// A failed file does not stop the run. An error that occurs one time, in some files together, has its own line:
/// <code>
/// FAIL  (one of Views/A.axaml, Views/B.axaml)    The error text, on one line
/// </code>
/// With <see cref="HostOptions.ChecksLayout"/>, each layout problem has its own line below the line of its file:
/// <code>
/// check  Views/Main.axaml    CutText    TextBlock#lblTitle    0,0 20x19    Hello    A part of the text does not show.
/// </code>
/// With <see cref="HostOptions.ComparePath"/>, each file and the gallery that do not look like their saved picture have a line too:
/// <code>
/// diff  Views/Main.axaml    12 of 1024000 pixels are different, in 10,20 6x2.
/// </code>
/// A difference gives <see cref="ExitReason.ComparisonFailed"/>, if all snapshots are good. See <see cref="SnapshotComparison"/>.
/// The gallery has no check. A layout problem gives <see cref="ExitReason.ChecksFailed"/>, if all snapshots are good.
/// A skipped file has no PNG, and does not make the run fail. See <see cref="SnapshotSkip"/>.
/// </para>
/// <see cref="HostMode.Snapshot"/> also saves the visual tree of the view with <see cref="VisualTreeDump"/>, if the options have a tree path.
/// With <see cref="HostOptions.State"/>, one element of the view gets a state first. A view without that element gives an error and no PNG.
/// With <see cref="HostOptions.Variants"/>, it does all of this one time for each variant. See <see cref="HostOptions.For"/>.
/// A failed load gives no tree file. If the options have a report path, it also saves a <see cref="SnapshotReport"/>.
/// Each PNG has the size, the theme, and the culture of the options, if they are set. The control gallery ignores the size.
/// With <see cref="HostOptions.FitsContent"/>, each PNG has the size of the view content, in the limits of the size.
/// The animations of each PNG are at a fixed time. See <see cref="SnapshotClock"/>.
/// Each PNG waits for the settle time after the window shows. In <see cref="HostMode.SnapshotAll"/>, some windows are open together,
/// and share one wait. Each of them still gets the full time. A view that takes the focus gets its own window and wait. The errors go to the standard error stream.
/// </remarks>
/// <param name="projects">The projects of the preview.</param>
/// <param name="services">The design services that create the ViewModels.</param>
/// <param name="createTarget">Gives new styles of the target app. A window owns its styles, so each PNG needs new ones.</param>
/// <param name="settleDelay">The time that layout, bindings, and image loads get before each PNG.</param>
internal sealed class SnapshotRunner(ProjectSet projects, DesignServices services, Func<AppStylesCopy> createTarget, TimeSpan settleDelay)
{
    // The windows of one batch are in memory together.
    private const int BatchSize = 8;

    // The end of one animation can start the next one.
    private const int AnimationRounds = 2;

    // A view that posts jobs without an end must not stop the run.
    private static readonly TimeSpan idleLimit = TimeSpan.FromSeconds(2);

    // The exit code tells only one problem. The first one of this list wins.
    private static readonly ExitReason[] failures = [ExitReason.RenderFailed, ExitReason.ComparisonFailed, ExitReason.ChecksFailed];

    private const string SummaryFileName = "summary.txt";
    private const string GalleryFileName = "axview-gallery.png";
    private const string GalleryName = "(control gallery)";

    private readonly PreviewRenderer renderer = projects.CreateViewRenderer(services);

    // The size of the last window without others. All windows of a variant ask for the same size.
    private Size? singleSize;

    private bool hasClockWarning;

    /// <summary>Runs the snapshot mode of the options.</summary>
    /// <param name="options">The options of the host. Their mode is <see cref="HostMode.Snapshot"/> or <see cref="HostMode.SnapshotAll"/>.</param>
    /// <returns><see cref="ExitReason.Ok"/> when all snapshots are good.</returns>
    /// <exception cref="ArgumentException">The options select no snapshot mode.</exception>
    public async Task<ExitReason> RunAsync(HostOptions options)
    {
        if (options.SnapshotVariants is not { Count: > 0 } variants)
        {
            return await RunVariantAsync(options);
        }

        List<ExitReason> reasons = [];
        foreach (SnapshotVariant variant in variants)
        {
            await Console.Error.WriteLineAsync($"axview: variant {variant.Name}");

            // Each variant has its own window size.
            singleSize = null;
            ExitReason reason = await RunVariantAsync(options.For(variant));
            if (reason == ExitReason.BadArguments)
            {
                return reason;
            }

            reasons.Add(reason);
        }

        return WorstOf(reasons);
    }

    private async Task<ExitReason> RunVariantAsync(HostOptions options)
    {
        using CultureScope culture = new(options.Culture);
        return await SaveModeAsync(options);
    }

    private Task<ExitReason> SaveModeAsync(HostOptions options) =>
        options switch
        {
            { SnapshotAllDirectory: string directory } => SaveProjectAsync(options, directory),
            { SnapshotPath: string png } => SaveFileAsync(options, png),
            _ => throw new ArgumentException("The options select no snapshot mode.", nameof(options)),
        };

    // Gives true for a good snapshot.
    private static bool AddSummaryLine(StringBuilder summary, string name, string? error)
    {
        if (error is null)
        {
            _ = summary.AppendLine(CultureInfo.InvariantCulture, $"ok\t{name}");
            return true;
        }

        _ = summary.AppendLine(CultureInfo.InvariantCulture, $"FAIL\t{name}\t{error.ReplaceLineEndings(" ")}");
        return false;
    }

    private async Task<ExitReason> SaveFileAsync(HostOptions options, string png)
    {
        using LogCapture log = LogCapture.Start();
        string? viewModelName = options.ViewModelName;
        Type? viewModelType = null;
        if (viewModelName is not null)
        {
            viewModelType = ViewModelCatalog.Find(projects.ViewAssembly, services, viewModelName);
            if (viewModelType is null)
            {
                string viewModelError = $"No ViewModel '{viewModelName}' that the design services can create.";
                await Console.Error.WriteLineAsync($"axview: error: {viewModelError}");
                SaveReport(options, SnapshotReport.Create(options.AxamlPath, ExitReason.BadArguments, TimeSpan.Zero, viewModelError, null, log.Entries));
                return ExitReason.BadArguments;
            }
        }

        Stopwatch loadWatch = Stopwatch.StartNew();
        SnapshotWindow window = new(renderer, options.AxamlPath, createTarget(), viewModelType);
        TimeSpan loadTime = loadWatch.Elapsed;
        string? error = await SaveAsync(window, png, options, options.TreePath);
        SnapshotDifference? difference = error is null ? FindDifference(options.ComparePath, png) : null;
        ExitReason reason = ReasonOf(error is null, difference is not null, window.Findings is { Count: > 0 });
        if (error is not null)
        {
            await Console.Error.WriteLineAsync($"axview: error: {error}");
        }

        foreach (LayoutFinding finding in window.Findings ?? [])
        {
            await Console.Error.WriteLineAsync($"axview: check: {finding.ToLine()}");
        }

        if (difference is not null)
        {
            await Console.Error.WriteLineAsync($"axview: diff: {difference.Message}");
        }

        XamlLocation? location = error is null ? null : window.ErrorLocation;
        SaveReport(options, SnapshotReport.Create(options.AxamlPath, reason, loadTime, error, location, log.Entries, window.Findings, difference));
        return reason;
    }

    private static ExitReason ReasonOf(bool isGood, bool hasDifferences, bool hasFindings) =>
        WorstOf(
        [
            isGood ? ExitReason.Ok : ExitReason.RenderFailed,
            hasDifferences ? ExitReason.ComparisonFailed : ExitReason.Ok,
            hasFindings ? ExitReason.ChecksFailed : ExitReason.Ok,
        ]);

    private static ExitReason WorstOf(IReadOnlyList<ExitReason> reasons) => failures.FirstOrDefault(reasons.Contains, ExitReason.Ok);

    private static SnapshotDifference? FindDifference(string? savedPng, string png) =>
        savedPng is null ? null : SnapshotComparison.Compare(savedPng, png);

    private static void SaveReport(HostOptions options, SnapshotReport report)
    {
        if (options.ReportPath is string reportPath)
        {
            report.Save(reportPath);
        }
    }

    private async Task<ExitReason> SaveProjectAsync(HostOptions options, string outputDirectory)
    {
        string projectDirectory = options.ProjectDirectory;
        _ = Directory.CreateDirectory(outputDirectory);
        string NameOf(string file) => Path.GetRelativePath(projectDirectory, file).Replace(Path.DirectorySeparatorChar, '/');
        StringBuilder summary = new();
        bool isGood = true;
        bool hasDifferences = false;

        // The name is the path of the PNG in both folders.
        void Compare(string name, string pngName, string? error)
        {
            string? savedPng = options.ComparePath is null ? null : Path.Combine(options.ComparePath, pngName);
            if (error is null && FindDifference(savedPng, Path.Combine(outputDirectory, pngName)) is SnapshotDifference difference)
            {
                hasDifferences = true;
                _ = summary.AppendLine(CultureInfo.InvariantCulture, $"diff\t{name}\t{difference.Message}");
            }
        }

        IReadOnlyList<string> catalog = AxamlCatalog.List(projectDirectory);
        Dictionary<string, string> skipReasons = [];
        foreach (string file in catalog)
        {
            if (SnapshotSkip.FindReason(file) is string reason)
            {
                skipReasons[file] = reason;
            }
        }

        // The window of the gallery is without others. Thus it tells the size that the screen allows, before the first batch.
        string? galleryError = await SaveGalleryAsync(Path.Combine(outputDirectory, GalleryFileName), options);
        Dictionary<string, string?> errors = [];
        Dictionary<string, IReadOnlyList<LayoutFinding>> findings = [];
        List<(string Name, string Error)> lostErrors = [];
        foreach (string[] files in catalog.Where(file => !skipReasons.ContainsKey(file)).Chunk(BatchSize))
        {
            string[] pngs = [.. files.Select(file => Path.Combine(outputDirectory, Path.ChangeExtension(NameOf(file), ".png")))];
            (IReadOnlyList<string?> batchErrors, string? lostError) = await SaveBatchAsync(files, pngs, options, findings);
            for (int i = 0; i < files.Length; i++)
            {
                errors[files[i]] = batchErrors[i];
            }

            if (lostError is not null)
            {
                lostErrors.Add(($"(one of {string.Join(", ", files.Select(NameOf))})", lostError));
            }
        }

        foreach (string file in catalog)
        {
            if (skipReasons.TryGetValue(file, out string? skipReason))
            {
                _ = summary.AppendLine(CultureInfo.InvariantCulture, $"skip\t{NameOf(file)}\t{skipReason}");
            }
            else
            {
                isGood &= AddSummaryLine(summary, NameOf(file), errors[file]);
                Compare(NameOf(file), Path.ChangeExtension(NameOf(file), ".png"), errors[file]);
                foreach (LayoutFinding finding in findings.GetValueOrDefault(file, []))
                {
                    _ = summary.AppendLine(CultureInfo.InvariantCulture, $"check\t{NameOf(file)}\t{finding.ToLine()}");
                }
            }
        }

        foreach ((string name, string error) in lostErrors)
        {
            isGood &= AddSummaryLine(summary, name, error);
        }

        isGood &= AddSummaryLine(summary, GalleryName, galleryError);
        Compare(GalleryName, GalleryFileName, galleryError);

        string summaryText = summary.ToString();
        await File.WriteAllTextAsync(Path.Combine(outputDirectory, SummaryFileName), summaryText);
        await Console.Error.WriteAsync(summaryText);
        return ReasonOf(isGood, hasDifferences, findings.Values.Any(found => found.Count > 0));
    }

    // Gives the error of the gallery, or null for a good snapshot. The gallery runs code of the app, and can fail in each step.
    private async Task<string?> SaveGalleryAsync(string png, HostOptions options)
    {
        string? jobError = null;
        Action unsubscribe = DispatcherErrors.Subscribe(ex => jobError = ExceptionText.Describe(ex));
        try
        {
            AppStylesCopy target = createTarget();
            SnapshotWindow window = new(ControlGallery.Create(target.Styles, target.Resources), target);
            string? error = await SaveAsync(window, png, options);
            singleSize = window.SavedSize;
            return error ?? jobError;
        }
        catch (Exception ex)
        {
            return ExceptionText.Describe(ex);
        }
        finally
        {
            unsubscribe();
        }
    }

    // Gives the error of each file, or null for a good snapshot. The lost error occurred in the batch, but in no single snapshot.
    // For example, only the first load of a view throws it. No file can then be named.
    // The findings get the layout problems of each file.
    private async Task<(IReadOnlyList<string?> Errors, string? LostError)> SaveBatchAsync(
        string[] files, string[] pngs, HostOptions options, Dictionary<string, IReadOnlyList<LayoutFinding>> findings)
    {
        List<SnapshotWindow> windows = [];
        string?[] errors = new string?[files.Length];
        bool[] needsOwnWindow = new bool[files.Length];
        string? batchError = null;
        try
        {
            for (int i = 0; i < files.Length; i++)
            {
                SnapshotWindow window = new(renderer, files[i], createTarget());
                windows.Add(window);
                errors[i] = window.Error;
                Prepare(window, pngs[i], options);
                window.Show();
            }

            await SettleAsync(windows);
            for (int i = 0; i < files.Length; i++)
            {
                SaveAndCheck(windows[i], pngs[i], options);
                findings[files[i]] = windows[i].Findings ?? [];
            }

            // Each open window gets each dispatcher error. Thus the batch cannot tell which file caused it.
            batchError = windows.Where((window, i) => window.Error != errors[i]).Select(window => window.Error).FirstOrDefault();

            // Only the active window shows the focus. Thus a view that takes the focus needs a window without others.
            needsOwnWindow = [.. windows.Select(window => batchError is not null || window.HasFocusedView)];
        }
        catch (Exception ex)
        {
            // Layout runs user code. It can throw any exception. The single snapshots below give the error to its file.
            batchError = ExceptionText.Describe(ex);
            Array.Fill(needsOwnWindow, true);
        }
        finally
        {
            windows.ForEach(window => window.Close());
        }

        for (int i = 0; i < files.Length; i++)
        {
            // One window without others tells the size that the screen allows. The next windows of that size are good.
            if (needsOwnWindow[i] || !windows[i].HasSingleSize(singleSize))
            {
                SnapshotWindow window = new(renderer, files[i], createTarget());
                errors[i] = await SaveAsync(window, pngs[i], options);
                findings[files[i]] = window.Findings ?? [];
                singleSize = window.SavedSize ?? singleSize;
            }
        }

        bool isLost = batchError is not null && !errors.Contains(batchError);
        return (errors, isLost ? batchError : null);
    }

    private static void Prepare(SnapshotWindow window, string png, HostOptions options)
    {
        window.PreviewSize = options.Size ?? PreviewSize.Fit;
        window.FitsContent = options.FitsContent;
        window.ShowTheme(options.Theme ?? PreviewTheme.Default);
        window.ShowCulture(options.Culture);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(png))!);
    }

    // The check needs the layout of the PNG.
    private static void SaveAndCheck(SnapshotWindow window, string png, HostOptions options)
    {
        window.Save(png);
        if (options.ChecksLayout)
        {
            window.CheckLayout();
        }
    }

    // The jobs of the open windows can take longer than the delay. Thus also wait until the dispatcher did them.
    private async Task SettleAsync(IReadOnlyList<SnapshotWindow> windows)
    {
        await Task.Delay(settleDelay);
        await WaitUntilIdleAsync();
        if (!hasClockWarning && windows.Any(window => !window.HasSnapshotClock))
        {
            hasClockWarning = true;
            await Console.Error.WriteLineAsync("axview: AxView cannot set the animation time in this Avalonia version. An animation can be different in each run.");
        }

        for (int i = 0; i < AnimationRounds; i++)
        {
            foreach (SnapshotWindow window in windows)
            {
                window.AdvanceAnimations();
            }

            await WaitUntilIdleAsync();
        }
    }

    private static async Task WaitUntilIdleAsync()
    {
        Task idle = Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background).GetTask();
        _ = await Task.WhenAny(idle, Task.Delay(idleLimit));
    }

    // Gives the error of the snapshot, or null for a good snapshot.
    private async Task<string?> SaveAsync(SnapshotWindow window, string png, HostOptions options, string? treePath = null)
    {
        try
        {
            // A theme change runs the code of the view.
            Prepare(window, png, options);
            window.Show();
            await SettleAsync([window]);
            if (options.State is StateRequest state && window.View is Control shown)
            {
                if (ElementSearch.Find(shown, state.Element) is not Control element)
                {
                    return ElementSearch.DescribeMissing(shown, state.Element);
                }

                // A style can start an animation for the state. Thus wait again.
                ControlGallery.ApplyState(element, Enum.Parse<GalleryState>(state.State.ToString()));
                await SettleAsync([window]);
            }

            SaveAndCheck(window, png, options);
            if (treePath is not null && window.View is Control view)
            {
                // The bounds need the layout of the PNG, and the window must still be open.
                VisualTreeDump.Save(view, treePath);
            }

            return window.Error;
        }
        catch (Exception ex)
        {
            // Layout runs user code. It can throw any exception. A snapshot-all run goes on with the next file.
            return ExceptionText.Describe(ex);
        }
        finally
        {
            window.Close();
        }
    }
}
