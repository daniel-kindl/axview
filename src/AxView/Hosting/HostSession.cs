using AxView.Building;
using AxView.Packages;
using AxView.Protocol;
using AxView.Resolution;

namespace AxView.Hosting;

/// <summary>Runs the host for one file, and starts it again when the preview needs another process.</summary>
/// <remarks>
/// The session starts the host again in these conditions:
/// <list type="bullet">
/// <item><description>The user opens a file of another project.</description></item>
/// <item><description>A code file of the project changes. The session builds the app before the next host.</description></item>
/// </list>
/// When the app has no output, or a code file is newer than the found output, the session builds the app before the first host.
/// If the launcher cannot prepare the file of the other project, the host starts again on the previous file.
/// If the build fails or the user cancels it, the host starts again on the old app output. Without an old output, the session stops.
/// The host then shows the setup error. A snapshot run stops instead.
/// </remarks>
/// <param name="resolver">Finds the preview target of each file.</param>
/// <param name="hostProcess">Runs each host.</param>
/// <param name="outputBuilder">Builds the app before a host starts again on a changed project.</param>
/// <param name="shellApps">Makes a desktop app for a library that no built desktop app uses.</param>
/// <param name="buildDisplay">Shows the progress of each build.</param>
/// <param name="log">Receives a line for each host that the session starts.</param>
/// <param name="settingsFile">The settings file that keeps the window, the theme, and the preview size of each preview host.</param>
internal sealed class HostSession(
    PreviewTargetResolver resolver,
    IHostProcess hostProcess,
    IOutputBuilder outputBuilder,
    ShellApps shellApps,
    IBuildDisplay buildDisplay,
    TextWriter log,
    string settingsFile)
{
    /// <summary>Makes a session that runs the installed host and takes the XAML loader and the chrome theme from NuGet.</summary>
    /// <param name="settingsFile">The settings file that keeps the window, the theme, and the preview size of each preview host.</param>
    /// <param name="buildDisplay">Shows the progress of each build.</param>
    public static HostSession CreateDefault(string settingsFile, IBuildDisplay buildDisplay)
    {
        WindowHandOver hosts = new(DotnetHostProcess.ForInstalledHost, buildDisplay);
        return Create(hosts, settingsFile, hosts);
    }

    /// <summary>Makes a session that takes the XAML loader and the chrome theme from NuGet.</summary>
    /// <param name="hostProcess">Runs each host.</param>
    /// <param name="settingsFile">The settings file that keeps the window, the theme, and the preview size of each preview host.</param>
    /// <param name="buildDisplay">Shows the progress of each build.</param>
    public static HostSession Create(IHostProcess hostProcess, string settingsFile, IBuildDisplay buildDisplay)
    {
        PreviewTargetResolver resolver = new(new NuGetPackageSource());
        ShellApps shellApps = new(ShellApps.DefaultRoot, new DotnetProjectFactsReader(), Console.Error);
        return new HostSession(resolver, hostProcess, new DotnetOutputBuilder(), shellApps, buildDisplay, Console.Error, settingsFile);
    }

    /// <param name="axamlPath">The first file to show.</param>
    /// <param name="outputDir">The app output to use, or null to find it.</param>
    /// <param name="opened">Called with each file that the session opens.</param>
    /// <param name="snapshot">The snapshot options, or null for the interactive preview.</param>
    /// <returns>The exit code of the last host.</returns>
    /// <exception cref="PreviewSetupException">The launcher cannot prepare the first file, or the build failed before a snapshot or without an old app output.</exception>
    public async Task<int> RunAsync(string axamlPath, string? outputDir, Action<string> opened, SnapshotRequest? snapshot = null)
    {
        snapshot ??= SnapshotRequest.None;
        string handOffFile = Path.Combine(Path.GetTempPath(), $"axview-hand-off-{Guid.NewGuid():N}.json");
        PreviewTarget target = await OpenAsync(axamlPath, outputDir, opened);
        string? setupError = null;
        try
        {
            // A given output is the choice of the user. A found output can be older than the code.
            if ((outputDir is null) && target.IsOutputOlderThanCode())
            {
                if (snapshot.IsSnapshot)
                {
                    // A snapshot has no window for the build error. A PNG of the old code would look like a good result.
                    await BuildTargetAsync(target);
                }
                else
                {
                    setupError = await TryBuildAsync(target);
                }
            }

            while (true)
            {
                await log.WriteLineAsync($"axview: {target.AssemblyName} in '{target.Output.Directory}'");
                HostOptions options = target.ToHostOptions(snapshot.Path, handOffFile, snapshot.AllDirectory) with
                {
                    SetupError = setupError,
                    ViewModelName = snapshot.ViewModelName,
                    Size = snapshot.Size,
                    Theme = snapshot.Theme,
                    TreePath = snapshot.TreePath,
                    ReportPath = snapshot.ReportPath,
                    FitsContent = snapshot.FitsContent,
                    ChecksLayout = snapshot.ChecksLayout,
                    Variants = snapshot.Variants,
                    Culture = snapshot.Culture,
                    ComparePath = snapshot.ComparePath,
                    State = snapshot.State,
                };

                // A snapshot must not depend on the last window of the user.
                options = options with { SettingsFile = options.Mode == HostMode.Preview ? settingsFile : null };
                int exitCode = await hostProcess.RunAsync(target, options);
                HandOff? handOff = HandOff.Take(handOffFile, exitCode);
                if (handOff is null)
                {
                    return exitCode;
                }

                setupError = null;
                try
                {
                    if (handOff.Reason == ExitReason.Rebuild)
                    {
                        // The file of the hand-off is in the same project. On a build error, the next host shows it.
                        target = target with { AxamlPath = handOff.NextFile };
                        bool isShell = ShellApps.IsShell(target.Output);
                        if (!isShell)
                        {
                            await BuildTargetAsync(target);
                        }

                        // The project files can have changed too. Thus the shell app must be made again before the build.
                        target = await OpenAsync(handOff.NextFile, outputDir, opened, mustBuildShell: isShell);

                        if (isShell && !ShellApps.IsShell(target.Output) && target.IsOutputOlderThanCode())
                        {
                            // The search can find a desktop app that the user built after the start of this session.
                            await BuildTargetAsync(target);
                        }
                    }
                    else
                    {
                        // The given output belongs to the first project only.
                        target = await OpenAsync(handOff.NextFile, outputDir: null, opened);
                        outputDir = null;
                    }
                }
                catch (PreviewSetupException ex)
                {
                    setupError = handOff.Reason == ExitReason.Rebuild ? ex.Message : $"Cannot open the file: {ex.Message}";
                    await log.WriteLineAsync($"axview: {ex.Message}");
                }
            }
        }
        finally
        {
            await hostProcess.CloseWindowAsync();
            File.Delete(handOffFile);
        }
    }

    private async Task BuildAsync(AppOutput output)
    {
        await log.WriteLineAsync($"axview: build of the app in '{output.Directory}'");
        using IBuildProgress progress = buildDisplay.Show(output.AppName);
        await outputBuilder.BuildAsync(output, progress, progress.Cancellation);
    }

    // Another session can use the same shell app. Thus its build needs the lock.
    private Task BuildTargetAsync(PreviewTarget target) => BuildWithChangesAsync(
        target.ProjectDirectories,
        () => ShellApps.IsShell(target.Output) ? shellApps.BuildAsync(target.Output, BuildAsync, buildDisplay.Closed) : BuildAsync(target.Output));

    // No host watches the code during a build. One more build has the changes of that time. A build that writes code files must not repeat for ever.
    private static async Task BuildWithChangesAsync(IReadOnlyList<string> projectDirectories, Func<Task> build)
    {
        IReadOnlySet<(string Path, DateTime Time)> code = ProjectSources.FindCode(projectDirectories);
        await build();
        if (!ProjectSources.FindCode(projectDirectories).SetEquals(code))
        {
            await build();
        }
    }

    // On a build error, the host starts on the old output and shows the error.
    private async Task<string?> TryBuildAsync(PreviewTarget target)
    {
        try
        {
            await BuildTargetAsync(target);
            return null;
        }
        catch (PreviewSetupException ex)
        {
            await log.WriteLineAsync($"axview: {ex.Message}");
            return ex.Message;
        }
    }

    private async Task<PreviewTarget> OpenAsync(
        string axamlPath, string? outputDir, Action<string> opened, bool mustBuildShell = false)
    {
        PreviewTarget target;
        try
        {
            target = resolver.Resolve(axamlPath, outputDir);
        }
        catch (PreviewSetupException ex) when (ex.ProjectWithoutApp is not null)
        {
            IReadOnlyList<string> apps = DesktopApps.FindAppsFor(ex.ProjectWithoutApp);
            target = apps.Count > 0
                ? await OpenInNewOutputAsync(axamlPath, ex.ProjectWithoutApp, apps)
                : await OpenInShellAsync(axamlPath, ex.ProjectWithoutApp, mustBuildShell);
        }

        opened(target.AxamlPath);
        return target;
    }

    // A new clone has no app output. Only the user knows which one of two apps has the right styles.
    private async Task<PreviewTarget> OpenInNewOutputAsync(string axamlPath, string projectPath, IReadOnlyList<string> apps)
    {
        if (apps.Count > 1)
        {
            throw new PreviewSetupException(
                $"More than one app uses '{projectPath}', and no app has a build. Build the app for the preview:{Environment.NewLine}" +
                string.Join(Environment.NewLine, apps));
        }

        string app = apps[0];
        string directory = Path.GetDirectoryName(app)!;
        await log.WriteLineAsync($"axview: '{app}' has no build. AxView builds it.");

        // Only the build knows the folder of its output. The builder needs the name of the app and a folder below or at the project.
        AppOutput unbuilt = AppOutput.FromRuntimeConfig(Path.Combine(directory, ProjectAssembly.ReadNameOrFileName(app) + ".runtimeconfig.json"));
        await BuildWithChangesAsync([directory, .. ProjectReferences.FindDirectories([app])], () => BuildAsync(unbuilt));
        return resolver.Resolve(axamlPath, outputDir: null);
    }

    // The next search finds a desktop app first, if the user builds one later.
    private async Task<PreviewTarget> OpenInShellAsync(string axamlPath, string projectPath, bool mustBuild)
    {
        await log.WriteLineAsync($"axview: no built desktop app uses '{projectPath}'. AxView uses its own shell app.");
        AppOutput output = await shellApps.OpenAsync(projectPath, mustBuild, BuildAppAsync, buildDisplay.Closed);
        return resolver.Resolve(axamlPath, output.Directory);

        // The restore comes before the build. It gives the references that only MSBuild can read.
        Task BuildAppAsync(AppOutput app) => BuildWithChangesAsync(
            [Path.GetDirectoryName(projectPath)!, .. ProjectReferences.FindDirectories([projectPath])], () => BuildAsync(app));
    }
}
