using AxView.Building;

namespace AxView.Tests.Launcher;

public sealed class OnDemandUiTests
{
    [Fact]
    public void Run_WithoutAWindow_DoesNotStartTheFramework()
    {
        bool isStarted = false;
        using OnDemandUi ui = new(() => isStarted = true);

        int exitCode = ui.Run(() => Task.FromResult(4));

        Assert.Equal(4, exitCode);
        Assert.False(isStarted);
    }

    [Fact]
    public void Run_WhenTheSessionFails_ThrowsItsException()
    {
        using OnDemandUi ui = new(() => { });

        _ = Assert.Throws<InvalidOperationException>(() => ui.Run(() => throw new InvalidOperationException("No target.")));
    }

    [Fact]
    public async Task Run_WhenTheFrameworkDoesNotStart_GivesTheErrorToTheSessionAsync()
    {
        using OnDemandUi ui = new(() => throw new InvalidOperationException("No display."));
        TaskCompletionSource<Exception?> sessionError = new(TaskCreationOptions.RunContinuationsAsynchronously);

        Task<int> Session()
        {
            sessionError.SetResult(Record.Exception(() => ui.Invoke(() => 0)));
            return Task.FromResult(0);
        }

        _ = Assert.Throws<InvalidOperationException>(() => ui.Run(Session));

        // A session that gets no error waits without an end.
        Exception? error = await sessionError.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.Equal("No display.", error?.Message);
    }
}
