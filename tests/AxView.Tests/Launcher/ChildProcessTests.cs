using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;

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

    [Fact]
    public async Task RunAsync_ACancellation_StopsTheProcessAndItsChildAsync()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The test needs a POSIX shell.");
        using CancellationTokenSource stop = new();
        ConcurrentQueue<int> processes = new();
        void Receive(string line)
        {
            processes.Enqueue(int.Parse(line, CultureInfo.InvariantCulture));
            if (processes.Count == 2)
            {
                stop.Cancel();
            }
        }

        ProcessStartInfo shell = new("sh", ["-c", "echo $$; sleep 120 & echo $!; wait"]);
        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ChildProcess.RunAsync(shell, Receive, limit, stop.Token));

        Assert.Equal(2, processes.Count);
        Stopwatch watch = Stopwatch.StartNew();
        while (processes.Any(IsRunning) && (watch.Elapsed < limit))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);
        }

        Assert.DoesNotContain(processes, IsRunning);
    }

    [Fact]
    public async Task RunAsync_AChildThatHoldsTheOutput_DoesNotDelayTheEndAsync()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The test needs a POSIX shell.");
        ConcurrentQueue<string> lines = new();
        ProcessStartInfo shell = new("sh", ["-c", "sleep 120 & echo $!"]);

        int exitCode = await ChildProcess.RunAsync(shell, lines.Enqueue, limit, TestContext.Current.CancellationToken);

        Assert.Equal(0, exitCode);
        using Process child = Process.GetProcessById(int.Parse(Assert.Single(lines), CultureInfo.InvariantCulture));
        child.Kill();
    }

    private static bool IsRunning(int processId)
    {
        try
        {
            using Process process = Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    // The process runs for two minutes, longer than each test.
    private static ProcessStartInfo EndlessProcess() =>
        OperatingSystem.IsWindows() ? new ProcessStartInfo("ping", ["-n", "120", "127.0.0.1"]) : new ProcessStartInfo("sleep", ["120"]);
}
