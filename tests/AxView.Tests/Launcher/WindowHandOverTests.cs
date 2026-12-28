using AxView.Building;
using AxView.Hosting;
using AxView.Protocol;
using AxView.Resolution;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class WindowHandOverTests
{
    private static readonly HostOptions options = new("/src/Ui/Views/Main.axaml", "/src/Ui", "Ui", null, "loader.dll", null, "hand-off.json");
    private static readonly PreviewTarget target = new(
        options.AxamlPath, "/src/Ui", "Ui", AppOutput.FromRuntimeConfig("/src/Ui/bin/Ui.runtimeconfig.json"), "loader.dll", null, []);

    [Fact]
    public async Task RunAsync_KeepsTheWindowOpen_UntilTheNextWindowShowsAsync()
    {
        using FakeWindowHosts hosts = new();
        WindowHandOver handOver = new(hosts.Create, new FakeBuildDisplay());
        FakeWindowHost first = await HandOffAsync(handOver, hosts, ExitReason.Rebuild);

        Task<int> second = handOver.RunAsync(target, options);
        HostMessage? prepare = await first.ReadAsync();
        int hostsBeforeTheAnswer = hosts.Hosts.Count;
        first.Send(HostMessageKind.Ready, "/src/Ui/Views/Other.axaml");
        FakeWindowHost next = await hosts.NextAsync();
        Task<HostMessage?> close = first.ReadAsync();
        await Task.Delay(100, TestContext.Current.CancellationToken);
        bool isClosedTooEarly = close.IsCompleted;
        next.Send(HostMessageKind.Shown);

        Assert.Equal(HostMessageKind.Prepare, prepare?.Kind);
        Assert.Equal(1, hostsBeforeTheAnswer);
        Assert.False(isClosedTooEarly);
        Assert.Equal(HostMessageKind.Close, (await close)?.Kind);
        Assert.Equal("/src/Ui/Views/Other.axaml", next.Options.AxamlPath);
        next.Exit.SetResult(0);
        Assert.Equal(0, await second.WaitAsync(FakeWindowHost.Limit, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(nameof(ExitReason.Rebuild), true, true)]
    [InlineData(nameof(ExitReason.Rebuild), false, false)]
    [InlineData(nameof(ExitReason.SwitchProject), true, false)]
    public async Task RunAsync_WhenTheUserWorksInAnotherWindow_TheWindowAfterARebuildDoesNotTakeTheFocusAsync(string reason, bool isInactive, bool showsInactive)
    {
        using FakeWindowHosts hosts = new();
        WindowHandOver handOver = new(hosts.Create, new FakeBuildDisplay());
        FakeWindowHost first = await HandOffAsync(handOver, hosts, Enum.Parse<ExitReason>(reason));

        _ = handOver.RunAsync(target, options);
        _ = await first.ReadAsync();
        if (isInactive)
        {
            first.Send(HostMessageKind.Inactive);
        }

        first.Send(HostMessageKind.Ready);

        Assert.Equal(showsInactive, (await hosts.NextAsync()).Options.ShowsInactive);
    }

    [Fact]
    public async Task RunAsync_AfterAProjectSwitch_ShowsTheNewFileAsync()
    {
        using FakeWindowHosts hosts = new();
        WindowHandOver handOver = new(hosts.Create, new FakeBuildDisplay());
        FakeWindowHost first = await HandOffAsync(handOver, hosts, ExitReason.SwitchProject);

        _ = handOver.RunAsync(target, options with { AxamlPath = "/src/New/Main.axaml" });
        _ = await first.ReadAsync();
        first.Send(HostMessageKind.Ready, "/src/Ui/Views/Main.axaml");

        Assert.Equal("/src/New/Main.axaml", (await hosts.NextAsync()).Options.AxamlPath);
    }

    [Fact]
    public async Task Show_WithAnOpenWindow_ShowsTheBuildThereAsync()
    {
        using FakeWindowHosts hosts = new();
        FakeBuildDisplay display = new();
        WindowHandOver handOver = new(hosts.Create, display);
        FakeWindowHost first = await HandOffAsync(handOver, hosts, ExitReason.Rebuild);

        using IBuildProgress progress = handOver.Show("Desktop");

        Assert.Equal(new HostMessage(HostMessageKind.BuildStarted), await first.ReadAsync());
        Assert.Empty(display.Shown);
        Assert.False(progress.Cancellation.IsCancellationRequested);
        first.Send(HostMessageKind.CancelBuild);
        await CanceledAsync(progress.Cancellation);
    }

    [Fact]
    public void Show_WithoutAWindow_UsesTheOtherDisplay()
    {
        FakeBuildDisplay display = new();
        using FakeWindowHosts hosts = new();
        WindowHandOver handOver = new(hosts.Create, display);

        using IBuildProgress progress = handOver.Show("Desktop");

        Assert.Equal("Desktop", Assert.Single(display.Shown).AppName);
    }

    [Fact]
    public async Task RunAsync_WhenTheUserClosedTheWindowDuringTheBuild_StartsNoHostAsync()
    {
        using FakeWindowHosts hosts = new();
        WindowHandOver handOver = new(hosts.Create, new FakeBuildDisplay());
        FakeWindowHost first = await HandOffAsync(handOver, hosts, ExitReason.Rebuild);
        using IBuildProgress progress = handOver.Show("Desktop");

        first.Exit.SetResult(0);
        await CanceledAsync(progress.Cancellation);
        int exitCode = await handOver.RunAsync(target, options).WaitAsync(FakeWindowHost.Limit, TestContext.Current.CancellationToken);

        Assert.Equal(0, exitCode);
        _ = Assert.Single(hosts.Hosts);
    }

    [Fact]
    public async Task RunAsync_WhenTheNextHostFails_ClosesTheOldWindowAsync()
    {
        using FakeWindowHosts hosts = new();
        WindowHandOver handOver = new(hosts.Create, new FakeBuildDisplay());
        FakeWindowHost first = await HandOffAsync(handOver, hosts, ExitReason.Rebuild);

        Task<int> second = handOver.RunAsync(target, options);
        _ = await first.ReadAsync();
        first.Send(HostMessageKind.Ready);
        FakeWindowHost next = await hosts.NextAsync();
        next.Exit.SetResult(134);

        Assert.Equal(134, await second.WaitAsync(FakeWindowHost.Limit, TestContext.Current.CancellationToken));
        Assert.Equal(HostMessageKind.Close, (await first.ReadAsync())?.Kind);
        Assert.Equal(options.AxamlPath, next.Options.AxamlPath);
    }

    [Fact]
    public async Task RunAsync_KeepsTheBuildWindow_UntilTheFirstPreviewShowsAsync()
    {
        using FakeWindowHosts hosts = new();
        FakeBuildDisplay display = new();
        WindowHandOver handOver = new(hosts.Create, display);
        handOver.Show("Desktop").Dispose();

        Task<int> run = handOver.RunAsync(target, options);
        FakeWindowHost first = await hosts.NextAsync();
        bool isClosedTooEarly = display.IsClosed;
        first.Send(HostMessageKind.Shown);
        first.HandOff(ExitReason.Rebuild);
        _ = await run.WaitAsync(FakeWindowHost.Limit, TestContext.Current.CancellationToken);

        Assert.False(isClosedTooEarly);
        Assert.True(display.IsClosed);
    }

    [Fact]
    public async Task RunAsync_WhenTheUserClosedTheBuildWindow_StartsNoHostAsync()
    {
        using FakeWindowHosts hosts = new();
        WindowHandOver handOver = new(hosts.Create, new FakeBuildDisplay { Closed = new CancellationToken(canceled: true) });

        int exitCode = await handOver.RunAsync(target, options).WaitAsync(FakeWindowHost.Limit, TestContext.Current.CancellationToken);

        Assert.Equal(0, exitCode);
        Assert.Empty(hosts.Hosts);
    }

    [Fact]
    public async Task RunAsync_WhenTheUserClosesTheBuildWindowBeforeThePreviewShows_StopsTheHostAsync()
    {
        using FakeWindowHosts hosts = new();
        using CancellationTokenSource closed = new();
        WindowHandOver handOver = new(hosts.Create, new FakeBuildDisplay { Closed = closed.Token });
        Task<int> run = handOver.RunAsync(target, options);
        FakeWindowHost host = await hosts.NextAsync();

        await closed.CancelAsync();
        await CanceledAsync(host.Stop);
        bool isEndedTooEarly = run.IsCompleted;
        host.Exit.SetCanceled(host.Stop);

        Assert.False(isEndedTooEarly);
        Assert.Equal(0, await run.WaitAsync(FakeWindowHost.Limit, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RunAsync_WhenTheNextWindowDoesNotReport_ClosesTheOldWindowAsync()
    {
        using FakeWindowHosts hosts = new();
        WindowHandOver handOver = new(hosts.Create, new FakeBuildDisplay()) { ShowLimit = TimeSpan.FromMilliseconds(50) };
        FakeWindowHost first = await HandOffAsync(handOver, hosts, ExitReason.Rebuild);

        Task<int> second = handOver.RunAsync(target, options);
        _ = await first.ReadAsync();
        first.Send(HostMessageKind.Ready);
        FakeWindowHost next = await hosts.NextAsync();

        Assert.Equal(HostMessageKind.Close, (await first.ReadAsync())?.Kind);
        Assert.False(second.IsCompleted);
        next.Exit.SetResult(0);
        Assert.Equal(0, await second.WaitAsync(FakeWindowHost.Limit, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RunAsync_WhenTheFirstWindowDoesNotReport_KeepsTheBuildWindowAsync()
    {
        using FakeWindowHosts hosts = new();
        FakeBuildDisplay display = new();
        WindowHandOver handOver = new(hosts.Create, display) { ShowLimit = TimeSpan.FromMilliseconds(50) };

        Task<int> run = handOver.RunAsync(target, options);
        FakeWindowHost first = await hosts.NextAsync();
        await Task.Delay(300, TestContext.Current.CancellationToken);
        bool isClosedTooEarly = display.IsClosed;
        first.Exit.SetResult(0);
        _ = await run.WaitAsync(FakeWindowHost.Limit, TestContext.Current.CancellationToken);

        Assert.False(isClosedTooEarly);
        Assert.True(display.IsClosed);
    }

    [Fact]
    public async Task Closed_WhenTheUserClosesTheWindowBeforeTheNextHost_IsCanceledAsync()
    {
        using FakeWindowHosts hosts = new();
        WindowHandOver handOver = new(hosts.Create, new FakeBuildDisplay());
        FakeWindowHost first = await HandOffAsync(handOver, hosts, ExitReason.Rebuild);
        CancellationToken closed = handOver.Closed;
        bool isClosedTooEarly = closed.IsCancellationRequested;

        first.Exit.SetResult(0);

        Assert.False(isClosedTooEarly);
        await CanceledAsync(closed);
    }

    [Fact]
    public async Task CloseWindow_WhenTheHostDoesNotExit_StopsItsProcessAsync()
    {
        using FakeWindowHosts hosts = new();
        WindowHandOver handOver = new(hosts.Create, new FakeBuildDisplay()) { CloseLimit = TimeSpan.FromMilliseconds(50) };
        FakeWindowHost first = await HandOffAsync(handOver, hosts, ExitReason.Rebuild);

        Task closed = handOver.CloseWindowAsync();
        await CanceledAsync(first.Stop);
        bool isClosedTooEarly = closed.IsCompleted;
        first.Exit.SetCanceled(first.Stop);

        Assert.False(isClosedTooEarly);
        await closed.WaitAsync(FakeWindowHost.Limit, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task CloseWindow_WhenTheHostExits_DoesNotStopItsProcessAsync()
    {
        using FakeWindowHosts hosts = new();
        WindowHandOver handOver = new(hosts.Create, new FakeBuildDisplay());
        FakeWindowHost first = await HandOffAsync(handOver, hosts, ExitReason.Rebuild);

        Task closed = handOver.CloseWindowAsync();
        Assert.Equal(HostMessageKind.Close, (await first.ReadAsync())?.Kind);
        first.Exit.SetResult(0);

        await closed.WaitAsync(FakeWindowHost.Limit, TestContext.Current.CancellationToken);
        Assert.False(first.Stop.IsCancellationRequested);
    }

    [Fact]
    public async Task RunAsync_ASnapshot_GetsNoChannelAsync()
    {
        FakeHostProcess hosts = new();
        hosts.Enqueue(ExitReason.RenderFailed);

        int exitCode = await new WindowHandOver(_ => hosts, new FakeBuildDisplay()).RunAsync(target, options with { SnapshotPath = "shot.png" });

        Assert.Equal((int)ExitReason.RenderFailed, exitCode);
        Assert.Null(Assert.Single(hosts.Runs).ChannelName);
    }

    private static async Task<FakeWindowHost> HandOffAsync(WindowHandOver handOver, FakeWindowHosts hosts, ExitReason reason)
    {
        Task<int> run = handOver.RunAsync(target, options);
        FakeWindowHost host = await hosts.NextAsync();
        host.Send(HostMessageKind.Shown);
        host.HandOff(reason);
        Assert.Equal((int)reason, await run.WaitAsync(FakeWindowHost.Limit, TestContext.Current.CancellationToken));
        return host;
    }

    private static async Task CanceledAsync(CancellationToken token)
    {
        TaskCompletionSource canceled = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await using CancellationTokenRegistration registration = token.Register(canceled.SetResult);
        await canceled.Task.WaitAsync(FakeWindowHost.Limit, TestContext.Current.CancellationToken);
    }
}
