using AxView.Building;
using AxView.Hosting;
using AxView.Mcp;
using AxView.Protocol;
using AxView.Resolution;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class ViewSnapshotsTests
{
    [Fact]
    public async Task TakeAsync_GivesTheFilesOfTheHost_AndDeletesThemAsync()
    {
        using TempDir dir = new();
        ScriptedHost host = new(options =>
        {
            File.WriteAllText(options.SnapshotPath!, "png");
            File.WriteAllText(options.ReportPath!, "report");
            File.WriteAllText(options.TreePath!, "tree");
            return ExitReason.ChecksFailed;
        });

        ViewSnapshot snapshot = await TakeAsync(dir, host, hasTree: true);

        Assert.Equal("png"u8.ToArray(), snapshot.Png);
        Assert.Equal("report", snapshot.Report);
        Assert.Equal("tree", snapshot.Tree);
        Assert.Null(snapshot.Error);
        Assert.False(Directory.Exists(Path.GetDirectoryName(host.Options!.SnapshotPath)));
        Assert.Equal(PreviewTheme.Dark, host.Options.Theme);
    }

    [Fact]
    public async Task TakeAsync_FailedRender_GivesTheReportAndNoPictureAsync()
    {
        using TempDir dir = new();
        ScriptedHost host = new(options =>
        {
            File.WriteAllText(options.SnapshotPath!, "png");
            File.WriteAllText(options.ReportPath!, "report");
            return ExitReason.RenderFailed;
        });

        ViewSnapshot snapshot = await TakeAsync(dir, host);

        Assert.Null(snapshot.Png);
        Assert.Equal("report", snapshot.Report);
        Assert.NotNull(snapshot.Error);
    }

    [Fact]
    public async Task TakeAsync_HostWithoutAReport_GivesTheExitCodeAndTheOutputAsync()
    {
        using TempDir dir = new();
        ScriptedHost host = new(_ => ExitReason.SetupFailed, "Cannot open the display");

        ViewSnapshot snapshot = await TakeAsync(dir, host);

        Assert.Contains("exit code 4", snapshot.Error, StringComparison.Ordinal);
        Assert.Contains("Cannot open the display", snapshot.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TakeAsync_FileThatAxViewCannotPrepare_GivesTheReasonAsync()
    {
        using ViewSnapshots snapshots = new((_, _) => Session(new ScriptedHost(_ => ExitReason.Ok)));

        ViewSnapshot snapshot = await snapshots.TakeAsync(
            "/no/such/View.axaml", SnapshotRequest.None, hasTree: false, TestContext.Current.CancellationToken);

        Assert.Contains("View.axaml", snapshot.Error, StringComparison.Ordinal);
        Assert.Null(snapshot.Png);
    }

    [Fact]
    public async Task TakeAsync_FolderThatCannotBeDeleted_DoesNotBlockTheNextRequestAsync()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        ScriptedHost host = new(options =>
        {
            Directory.Delete(Path.GetDirectoryName(options.SnapshotPath)!, recursive: true);
            return ExitReason.SetupFailed;
        });
        using ViewSnapshots snapshots = new((_, _) => Session(host));
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(30));

        ViewSnapshot first = await snapshots.TakeAsync(view, SnapshotRequest.None, hasTree: false, limit.Token);
        ViewSnapshot second = await snapshots.TakeAsync(view, SnapshotRequest.None, hasTree: false, limit.Token);

        Assert.Contains("exit code 4", first.Error, StringComparison.Ordinal);
        Assert.Contains("exit code 4", second.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateHost_StopsWithTheRequestAndAfterAMinute_AndKeepsTheOutputOffTheConsole()
    {
        using CancellationTokenSource request = new();
        Action<string> receive = _ => { };

        DotnetHostProcess host = ViewSnapshots.CreateHost(receive, request.Token);

        Assert.Equal(request.Token, host.Cancellation);
        Assert.Equal(TimeSpan.FromMinutes(1), host.Timeout);
        Assert.Same(receive, host.OutputReceived);
    }

    [Fact]
    public async Task TakeAsync_GivesTheSessionTheTokenOfTheRequestAsync()
    {
        using CancellationTokenSource request = new();
        CancellationToken given = default;
        using ViewSnapshots snapshots = new((_, cancellation) =>
        {
            given = cancellation;
            return Session(new ScriptedHost(_ => ExitReason.Ok));
        });

        _ = await snapshots.TakeAsync("/no/such/View.axaml", SnapshotRequest.None, hasTree: false, request.Token);

        Assert.Equal(request.Token, given);
    }

    private static async Task<ViewSnapshot> TakeAsync(TempDir dir, ScriptedHost host, bool hasTree = false)
    {
        _ = dir.Write("Repo.sln");
        string view = AppFixture.WriteProject(dir, "Ui");
        using ViewSnapshots snapshots = new((received, _) =>
        {
            host.Received = received;
            return Session(host);
        });
        return await snapshots.TakeAsync(view, new SnapshotRequest(Theme: PreviewTheme.Dark), hasTree, TestContext.Current.CancellationToken);
    }

    private static HostSession Session(IHostProcess host) =>
        new(
            new PreviewTargetResolver(new FakePackageSource()),
            host,
            new FakeOutputBuilder(),
            new ShellApps("/none", new FakeProjectFactsReader("Not a library:"), TextWriter.Null),
            new FakeBuildDisplay(),
            TextWriter.Null,
            string.Empty);

    private sealed class ScriptedHost(Func<HostOptions, ExitReason> run, string? output = null) : IHostProcess
    {
        public HostOptions? Options { get; private set; }

        public Action<string>? Received { get; set; }

        public Task<int> RunAsync(PreviewTarget target, HostOptions options)
        {
            Options = options;
            if (output is not null)
            {
                Received?.Invoke(output);
            }

            return Task.FromResult((int)run(options));
        }
    }
}
