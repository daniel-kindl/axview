extern alias host;

using host::AxView.Host.Startup;

namespace AxView.Tests.Host;

public sealed class HostLoopTests
{
    [Fact]
    public void Run_HandledExceptions_ResumesTheLoopUntilItEnds()
    {
        List<string> handled = [];
        int resumes = 0;

        int exitCode = HostLoop.Run(
            () => throw new InvalidOperationException("first"),
            () => ++resumes == 1 ? throw new InvalidOperationException("second") : 3,
            ex =>
            {
                handled.Add(ex.Message);
                return true;
            });

        Assert.Equal(3, exitCode);
        Assert.Equal(["first", "second"], handled);
    }

    [Fact]
    public void Run_ExceptionThatNothingShows_StopsTheHost() =>
        Assert.Throws<InvalidOperationException>(
            () => HostLoop.Run(() => throw new InvalidOperationException("first"), () => 0, _ => false));
}
