using System.Diagnostics;

using AxView.Hosting;
using AxView.Packages;
using AxView.Resolution;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class NuGetPackageSourceTests
{
    private const string LoaderPackage = "Avalonia.Markup.Xaml.Loader";

    [Theory]
    [InlineData("net8.0")]
    [InlineData("netstandard2.0")]
    public void FindInCache_ReturnsTheAssemblyOfTheExactVersion(string tfm)
    {
        using TempDir dir = new();
        string loader = dir.Write($"avalonia.markup.xaml.loader/11.3.22/lib/{tfm}/Avalonia.Markup.Xaml.Loader.dll");
        _ = dir.Write("avalonia.markup.xaml.loader/11.3.20/lib/net8.0/Avalonia.Markup.Xaml.Loader.dll");

        Assert.Equal(loader, NuGetPackageSource.FindInCache(dir.Path, LoaderPackage, "11.3.22"));
    }

    [Fact]
    public void FindInCache_PrefersNet8OverNetStandard()
    {
        using TempDir dir = new();
        _ = dir.Write("avalonia.markup.xaml.loader/11.3.22/lib/netstandard2.0/Avalonia.Markup.Xaml.Loader.dll");
        string net8 = dir.Write("avalonia.markup.xaml.loader/11.3.22/lib/net8.0/Avalonia.Markup.Xaml.Loader.dll");

        Assert.Equal(net8, NuGetPackageSource.FindInCache(dir.Path, LoaderPackage, "11.3.22"));
    }

    [Fact]
    public void FindInCache_ReturnsTheAssemblyOfTheGivenPackage()
    {
        using TempDir dir = new();
        _ = dir.Write("avalonia.markup.xaml.loader/11.3.22/lib/net8.0/Avalonia.Markup.Xaml.Loader.dll");
        string theme = dir.Write("avalonia.themes.simple/11.3.22/lib/net8.0/Avalonia.Themes.Simple.dll");

        Assert.Equal(theme, NuGetPackageSource.FindInCache(dir.Path, "Avalonia.Themes.Simple", "11.3.22"));
    }

    [Fact]
    public void FindInCache_ReturnsNullWhenTheVersionIsNotCached()
    {
        using TempDir dir = new();

        Assert.Null(NuGetPackageSource.FindInCache(dir.Path, LoaderPackage, "11.3.22"));
    }

    [Fact]
    public void Find_UsesTheNuGetPackagesVariable_WithoutAskingNuGet()
    {
        using TempDir variableFolder = new();
        using TempDir defaultFolder = new();
        string loader = FakeNuGetCommands.WriteAssembly(variableFolder.Path, LoaderPackage, "12.2.1");
        FakeNuGetCommands commands = new(globalPackagesFolder: null);

        string found = new NuGetPackageSource(commands, variableFolder.Path, defaultFolder.Path).Find(LoaderPackage, "12.2.1");

        Assert.Equal(loader, found);
        Assert.Equal(0, commands.FolderRequests);
        Assert.Empty(commands.Restores);
    }

    [Fact]
    public void Find_TakesThePackageFromTheDefaultFolder_WithoutAskingNuGet()
    {
        using TempDir defaultFolder = new();
        string loader = FakeNuGetCommands.WriteAssembly(defaultFolder.Path, LoaderPackage, "12.2.1");
        FakeNuGetCommands commands = new(globalPackagesFolder: null);

        string found = new NuGetPackageSource(commands, null, defaultFolder.Path).Find(LoaderPackage, "12.2.1");

        Assert.Equal(loader, found);
        Assert.Equal(0, commands.FolderRequests);
    }

    [Fact]
    public void Find_TakesThePackageFromTheFolderThatNuGetGives_WithoutRestore()
    {
        using TempDir configuredFolder = new();
        using TempDir defaultFolder = new();
        string loader = FakeNuGetCommands.WriteAssembly(configuredFolder.Path, LoaderPackage, "12.2.1");
        FakeNuGetCommands commands = new(configuredFolder.Path);

        string found = new NuGetPackageSource(commands, null, defaultFolder.Path).Find(LoaderPackage, "12.2.1");

        Assert.Equal(loader, found);
        Assert.Empty(commands.Restores);
    }

    [Fact]
    public void Find_FindsTheRestoredPackageInTheFolderThatNuGetGives()
    {
        using TempDir configuredFolder = new();
        using TempDir defaultFolder = new();
        FakeNuGetCommands commands = new(configuredFolder.Path);

        string found = new NuGetPackageSource(commands, null, defaultFolder.Path).Find(LoaderPackage, "12.2.1");

        Assert.StartsWith(configuredFolder.Path, found, StringComparison.Ordinal);
        Assert.Equal([$"{LoaderPackage} 12.2.1"], commands.Restores);
    }

    [Fact]
    public void Find_UsesTheDefaultFolder_WhenNuGetGivesNoFolder()
    {
        using TempDir defaultFolder = new();
        FakeNuGetCommands commands = new(globalPackagesFolder: null) { RestoreTarget = defaultFolder.Path };

        string found = new NuGetPackageSource(commands, null, defaultFolder.Path).Find(LoaderPackage, "12.2.1");

        Assert.StartsWith(defaultFolder.Path, found, StringComparison.Ordinal);
    }

    [Fact]
    public void Find_NamesTheFolder_WhenTheRestoreGivesNoPackage()
    {
        using TempDir configuredFolder = new();
        using TempDir defaultFolder = new();
        FakeNuGetCommands commands = new(configuredFolder.Path) { RestoreTarget = null };

        PreviewSetupException error = Assert.Throws<PreviewSetupException>(
            () => new NuGetPackageSource(commands, null, defaultFolder.Path).Find(LoaderPackage, "12.2.1"));

        Assert.Contains(configuredFolder.Path, error.Message, StringComparison.Ordinal);
    }

    // The standard output belongs to the protocol of "axview --mcp".
    [Fact]
    public void Run_GivesTheOutputToTheWriter()
    {
        using StringWriter output = new();

        int exitCode = DotnetNuGetCommands.Run(new ProcessStartInfo(DotnetHost.Path(), ["--version"]), output);

        Assert.Equal(0, exitCode);
        Assert.Matches(@"^\d+\.\d+\.\d+", output.ToString());
    }

    [Theory]
    [InlineData("global-packages: /home/user/packages/", "/home/user/packages/")]
    [InlineData("info: some text\nglobal-packages: C:\\packages\\\n", "C:\\packages\\")]
    public void ParseGlobalPackagesFolder_ReturnsTheFolder(string output, string expected) =>
        Assert.Equal(expected, DotnetNuGetCommands.ParseGlobalPackagesFolder(output));

    [Theory]
    [InlineData("")]
    [InlineData("error: something failed")]
    [InlineData("global-packages:   ")]
    public void ParseGlobalPackagesFolder_ReturnsNull_WhenTheOutputHasNoFolder(string output) =>
        Assert.Null(DotnetNuGetCommands.ParseGlobalPackagesFolder(output));
}
