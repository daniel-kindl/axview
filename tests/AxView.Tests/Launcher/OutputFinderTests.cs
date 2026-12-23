using AxView.Resolution;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class OutputFinderTests
{
    [Fact]
    public void Find_ReturnsTheExecutableOutputThatContainsTheAssembly()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string project = dir.Write("src/Ui/Ui.csproj", "<Project />");
        _ = dir.Write("src/Ui/bin/Debug/net9.0/Ui.dll");
        _ = dir.Write("src/Ui/bin/Debug/net9.0/Ui.deps.json", "{}");
        string expected = WriteExecutableOutput(dir, "src/Desktop/bin/Debug/net9.0", "Desktop", "Ui");

        AppOutput output = OutputFinder.Find(project, "Ui");

        Assert.Equal(expected, output.Directory);
        Assert.Equal(Path.Combine(expected, "Desktop.deps.json"), output.DepsFile);
        Assert.Equal(Path.Combine(expected, "Desktop.runtimeconfig.json"), output.RuntimeConfig);
    }

    [Fact]
    public void Find_PrefersTheMostRecentlyBuiltOutput()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string project = dir.Write("src/Ui/Ui.csproj", "<Project />");
        string old = WriteExecutableOutput(dir, "src/A/bin/Debug/net9.0", "A", "Ui");
        string recent = WriteExecutableOutput(dir, "src/B/bin/Debug/net9.0", "B", "Ui");
        File.SetLastWriteTimeUtc(Path.Combine(old, "Ui.dll"), DateTime.UtcNow.AddHours(-1));
        File.SetLastWriteTimeUtc(Path.Combine(recent, "Ui.dll"), DateTime.UtcNow);

        AppOutput output = OutputFinder.Find(project, "Ui");

        Assert.Equal(recent, output.Directory);
    }

    [Fact]
    public void Find_PrefersADebugOutputToAMoreRecentReleaseOutput()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string project = dir.Write("src/Ui/Ui.csproj", "<Project />");
        string debug = WriteExecutableOutput(dir, "src/Desktop/bin/Debug/net9.0", "Desktop", "Ui");
        string release = WriteExecutableOutput(dir, "src/Desktop/bin/Release/net9.0", "Desktop", "Ui");
        File.SetLastWriteTimeUtc(Path.Combine(debug, "Ui.dll"), DateTime.UtcNow.AddHours(-1));
        File.SetLastWriteTimeUtc(Path.Combine(release, "Ui.dll"), DateTime.UtcNow);

        AppOutput output = OutputFinder.Find(project, "Ui");

        Assert.Equal(debug, output.Directory);
    }

    [Fact]
    public void Find_IgnoresOutputsWithoutAvaloniaDesktop()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string project = dir.Write("src/Ui/Ui.csproj", "<Project />");
        _ = dir.Write("src/Web/bin/Debug/net9.0/Ui.dll");
        _ = dir.Write("src/Web/bin/Debug/net9.0/Web.runtimeconfig.json", "{}");
        _ = dir.Write("src/Web/bin/Debug/net9.0/Web.deps.json", "{}");

        _ = Assert.Throws<PreviewSetupException>(() => OutputFinder.Find(project, "Ui"));
    }

    [Theory]
    [InlineData(".git")]
    [InlineData("node_modules")]
    [InlineData("src/Desktop/obj")]
    public void Find_SkipsAFolderThatNeverHasAnAppOutput(string folder)
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string project = dir.Write("src/Ui/Ui.csproj", "<Project />");
        _ = WriteExecutableOutput(dir, $"{folder}/Debug/net9.0", "Desktop", "Ui");

        _ = Assert.Throws<PreviewSetupException>(() => OutputFinder.Find(project, "Ui"));
    }

    [Fact]
    public void FromDirectory_UsesTheGivenOutput()
    {
        using TempDir dir = new();
        string output = WriteExecutableOutput(dir, "out", "Desktop", "Ui");

        AppOutput found = OutputFinder.FromDirectory(output, "Ui");

        Assert.Equal(output, found.Directory);
    }

    private static string WriteExecutableOutput(TempDir dir, string relativeDir, string exeName, string assemblyName)
    {
        _ = dir.Write($"{relativeDir}/{assemblyName}.dll");
        _ = dir.Write($"{relativeDir}/Avalonia.Desktop.dll");
        _ = dir.Write($"{relativeDir}/{exeName}.dll");
        _ = dir.Write($"{relativeDir}/{exeName}.deps.json", "{}");
        _ = dir.Write($"{relativeDir}/{exeName}.runtimeconfig.json", "{}");
        return Path.Combine(dir.Path, relativeDir.Replace('/', Path.DirectorySeparatorChar));
    }

    // The build gets the configuration from the output path relative to the project. The link of the bin folder must stay.
    [Fact]
    public void FromDirectory_OutputThroughLinks_ReplacesOnlyTheLinksAboveTheRepository()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows keeps the links.");
        using TempDir dir = new();
        string project = dir.Write("Desktop/Desktop.csproj", "<Project />");
        _ = dir.Write("Desktop/Desktop.sln");
        _ = AppFixture.WriteAppOutput(dir, "disk/Debug", "Desktop", "Ui");
        _ = Directory.CreateSymbolicLink(Path.Combine(dir.Path, "Desktop", "bin"), Path.Combine(dir.Path, "disk"));
        _ = Directory.CreateSymbolicLink(Path.Combine(dir.Path, "link"), Path.Combine(dir.Path, "Desktop"));

        AppOutput output = OutputFinder.FromDirectory(Path.Combine(dir.Path, "link", "bin", "Debug"), "Ui");

        Assert.Equal(Path.Combine(dir.Path, "Desktop", "bin", "Debug"), output.Directory);
        Assert.Equal(project, ProjectFinder.FindAppProject(output));
    }
}
