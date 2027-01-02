using AxView.Building;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class DesktopAppsTests
{
    private const string Desktop = """<ItemGroup><PackageReference Include="Avalonia.Desktop" /></ItemGroup>""";
    private const string App = "<PropertyGroup><OutputType>WinExe</OutputType></PropertyGroup>";
    private const string TestSdk = """<ItemGroup><PackageReference Include="Microsoft.NET.Test.Sdk" /></ItemGroup>""";
    private const string UsesUi = """<ItemGroup><ProjectReference Include="../Ui/Ui.csproj" /></ItemGroup>""";

    [Theory]
    [InlineData(App + Desktop + UsesUi, "", "", true)]
    [InlineData(App + UsesUi, Desktop, "", true)]
    [InlineData(Desktop + UsesUi, App, "", true)]
    [InlineData(App + UsesUi, "", Desktop, true)]
    [InlineData(App + Desktop, "", "", false)]
    [InlineData(Desktop + UsesUi, "", "", false)]
    [InlineData(App + UsesUi, "", "", false)]
    [InlineData(App + UsesUi + "<!-- \"Avalonia.Desktop\" -->", "", "", false)]
    public void FindAppsFor_ReadsTheProjectTheSharedFilesAndTheReferences(string app, string shared, string library, bool expected)
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        _ = dir.Write("src/App/Directory.Build.props", Project(shared));
        _ = dir.Write("src/App/App.csproj", Project(app));
        _ = dir.Write("src/Broken/Broken.csproj", "<Project");
        string ui = dir.Write("src/Ui/Ui.csproj", Project(library));

        IReadOnlyList<string> expectedApps = expected ? [Path.Combine(dir.Path, "src", "App", "App.csproj")] : [];
        Assert.Equal(expectedApps, DesktopApps.FindAppsFor(ui));
    }

    [Fact]
    public void FindAppsFor_TheProjectOfTheViewIsTheApp_GivesOnlyThatProject()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string app = dir.Write("src/App/App.csproj", Project(App + Desktop));
        _ = dir.Write("src/Demo/Demo.csproj", Project(App + Desktop + """<ItemGroup><ProjectReference Include="../App/App.csproj" /></ItemGroup>"""));

        Assert.Equal([app], DesktopApps.FindAppsFor(app));
    }

    // A test project can be an executable that references the desktop package, for example with xunit.v3.
    [Fact]
    public void FindAppsFor_PrefersAnAppToATestProject()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string ui = dir.Write("src/Ui/Ui.csproj", Project(string.Empty));
        string tests = dir.Write("src/A.Tests/A.Tests.csproj", Project(App + Desktop + UsesUi + TestSdk));

        Assert.Equal([tests], DesktopApps.FindAppsFor(ui));

        string app = dir.Write("src/App/App.csproj", Project(App + Desktop + UsesUi));

        Assert.Equal([app], DesktopApps.FindAppsFor(ui));
    }

    [Fact]
    public void FindAppsFor_GivesEachAppInTheOrderOfThePaths()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        string ui = dir.Write("src/Ui/Ui.csproj", Project(string.Empty));
        string second = dir.Write("src/B/B.csproj", Project(App + Desktop + UsesUi));
        string first = dir.Write("src/A/A.csproj", Project(App + Desktop + UsesUi));

        Assert.Equal([first, second], DesktopApps.FindAppsFor(ui));
    }

    private static string Project(string content) => $"<Project>{content}</Project>";
}
