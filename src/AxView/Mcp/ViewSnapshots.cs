using System.Collections.Concurrent;

using AxView.Building;
using AxView.Hosting;
using AxView.Protocol;
using AxView.Resolution;

namespace AxView.Mcp;

/// <summary>Takes each snapshot with a new host, as <c>axview --snapshot</c> does.</summary>
/// <remarks>
/// A new host always has the current code and styles of the app. The session builds the app first when its code is newer than its output.
/// The runs go one after the other, because two runs could build the same project together.
/// The files of a run are in a temporary folder. The run deletes the folder at the end.
/// </remarks>
/// <param name="createSession">Makes the session of one run. It gets the receiver of the host output and the token that stops the run.</param>
internal sealed class ViewSnapshots(Func<Action<string>, CancellationToken, HostSession> createSession) : IViewSnapshots, IDisposable
{
    private const int MaximumErrorLines = 20;

    /// <summary>The longest time that one host can run.</summary>
    public static readonly TimeSpan HostTimeout = TimeSpan.FromMinutes(1);

    private readonly SemaphoreSlim turn = new(1);

    /// <summary>Makes the snapshots of the installed host. The output of the host goes to the standard error stream.</summary>
    public static ViewSnapshots CreateDefault() =>
        new((received, cancellation) =>
        {
            void Receive(string line)
            {
                Console.Error.WriteLine(line);
                received(line);
            }

            // Only the preview window uses the settings file.
            return HostSession.Create(CreateHost(Receive, cancellation), string.Empty, new QuietBuildDisplay(cancellation));
        });

    /// <summary>Makes the host process of one run. It ends after <see cref="HostTimeout"/>, or when the client stops the request.</summary>
    /// <param name="received">Gets each output line of the host.</param>
    /// <param name="cancellation">Stops the host.</param>
    public static DotnetHostProcess CreateHost(Action<string> received, CancellationToken cancellation) =>
        new(AppContext.BaseDirectory, OutputShadow.DefaultRoot)
        {
            OutputReceived = received,
            Cancellation = cancellation,
            Timeout = HostTimeout,
        };

    /// <inheritdoc />
    public async Task<ViewSnapshot> TakeAsync(string axamlPath, SnapshotRequest request, bool hasTree, CancellationToken cancellation)
    {
        await turn.WaitAsync(cancellation);
        try
        {
            DirectoryInfo directory = Directory.CreateTempSubdirectory("axview-mcp-");
            try
            {
                return await TakeAsync(axamlPath, request, hasTree, directory.FullName, cancellation);
            }
            finally
            {
                Delete(directory);
            }
        }
        finally
        {
            _ = turn.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => turn.Dispose();

    private async Task<ViewSnapshot> TakeAsync(
        string axamlPath, SnapshotRequest request, bool hasTree, string directory, CancellationToken cancellation)
    {
        string png = Path.Combine(directory, "view.png");
        string report = Path.Combine(directory, "report.json");
        string tree = Path.Combine(directory, "tree.json");
        ConcurrentQueue<string> output = new();
        int exitCode;
        try
        {
            HostSession session = createSession(output.Enqueue, cancellation);
            exitCode = await session.RunAsync(
                axamlPath, outputDir: null, _ => { }, request with { Path = png, ReportPath = report, TreePath = hasTree ? tree : null });
        }
        catch (PreviewSetupException ex)
        {
            cancellation.ThrowIfCancellationRequested();
            return new ViewSnapshot(null, null, null, ex.Message);
        }

        string? reportText = await ReadAsync(report, cancellation);
        bool isGood = exitCode is (int)ExitReason.Ok or (int)ExitReason.ChecksFailed;
        if (!isGood || !File.Exists(png))
        {
            string error = reportText is null
                ? $"The preview host stopped with exit code {exitCode}.{Environment.NewLine}{string.Join(Environment.NewLine, output.TakeLast(MaximumErrorLines))}"
                : "The view did not render. The report has the error.";
            return new ViewSnapshot(null, reportText, null, error);
        }

        return new ViewSnapshot(await File.ReadAllBytesAsync(png, cancellation), reportText, await ReadAsync(tree, cancellation), null);
    }

    // A folder that stays does not make the result wrong.
    private static void Delete(DirectoryInfo directory)
    {
        try
        {
            directory.Delete(recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"axview: cannot delete '{directory.FullName}': {ex.Message}");
        }
    }

    private static async Task<string?> ReadAsync(string file, CancellationToken cancellation) =>
        File.Exists(file) ? await File.ReadAllTextAsync(file, cancellation) : null;
}
