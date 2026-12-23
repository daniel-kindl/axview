extern alias host;

using AxView.Tests.Fixtures;

using host::AxView.Host.Startup;

namespace AxView.Tests.Host;

public sealed class StartupProfileTests
{
    [Fact]
    public void Start_WithAndWithoutAFolder_DoesNotThrow()
    {
        using TempDir dir = new();

        StartupProfile.Start(null);
        StartupProfile.Start(dir.Path);
    }
}
