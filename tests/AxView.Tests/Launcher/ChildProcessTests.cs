using System.Collections.Concurrent;
using System.Diagnostics;

using AxView.Hosting;
using AxView.Resolution;

namespace AxView.Tests.Launcher;

public sealed class ChildProcessTests
{
    private static readonly TimeSpan limit = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task RunAsync_WithAReceiver_GivesItTheOutputAndReturnsTheExitCodeAsync()
    {
        ConcurrentQueue<string> lines = new();

        int exitCode = await ChildProcess.RunAsync(
            new ProcessStartInfo(DotnetHost.Path(), ["--version"]), lines.Enqueue, limit, TestContext.Current.CancellationToken);

        Assert.Equal(0, exitCode);
        Assert.Matches(@"^\d+\.\d+\.\d+", Assert.Single(lines));
    }

    [Fact]
    public async Task RunAsync_ProcessThatDoesNotEnd_StopsItAfterTheTimeoutAsync()
    {
        Stopwatch watch = Stopwatch.StartNew();

        PreviewSetupException error = await Assert.ThrowsAsync<PreviewSetupException>(
            () => ChildProcess.RunAsync(EndlessProcess(), _ => { }, TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken));

        Assert.Contains("1 seconds", error.Message, StringComparison.Ordinal);
        Assert.InRange(watch.Elapsed, TimeSpan.Zero, limit);
    }

    [Fact]
    public async Task RunAsync_ACancellation_StopsTheProcessAsync()
    {
        using CancellationTokenSource stop = new(TimeSpan.FromSeconds(1));
        Stopwatch watch = Stopwatch.StartNew();

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => ChildProcess.RunAsync(EndlessProcess(), _ => { }, Timeout.InfiniteTimeSpan, stop.Token));

        Assert.InRange(watch.Elapsed, TimeSpan.Zero, limit);
    }

    // The process runs for two minutes, longer than each test.
    private static ProcessStartInfo EndlessProcess() =>
        OperatingSystem.IsWindows() ? new ProcessStartInfo("ping", ["-n", "120", "127.0.0.1"]) : new ProcessStartInfo("sleep", ["120"]);
}
