using AxView.Resolution;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class PhysicalFolderTests
{
    [Fact]
    public void Resolve_LinkToALinkInThePath_GivesTheFolderWithoutLinks()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows keeps the links.");
        using TempDir dir = new();
        string root = PhysicalFolder.Resolve(dir.Path);
        _ = dir.Write("real/home/App/App.csproj");
        _ = Directory.CreateSymbolicLink(Path.Combine(dir.Path, "var"), "real");
        _ = Directory.CreateSymbolicLink(Path.Combine(dir.Path, "home"), Path.Combine(dir.Path, "var", "home"));

        string resolved = PhysicalFolder.Resolve(Path.Combine(dir.Path, "home", "App", "missing"));

        Assert.Equal(Path.Combine(root, "real", "home", "App", "missing"), resolved);
    }
}
