using AxView.Building;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class DesktopAppsTests
{
    private const string Desktop = """<ItemGroup><PackageReference Include="Avalonia.Desktop" /></ItemGroup>""";
    private const string App = "<PropertyGroup><OutputType>WinExe</OutputType></PropertyGroup>";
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
    public void HasAppFor_ReadsTheProjectTheSharedFilesAndTheReferences(string app, string shared, string library, bool expected)
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");
        _ = dir.Write("src/App/Directory.Build.props", Project(shared));
        _ = dir.Write("src/App/App.csproj", Project(app));
        _ = dir.Write("src/Broken/Broken.csproj", "<Project");
        string ui = dir.Write("src/Ui/Ui.csproj", Project(library));

        Assert.Equal(expected, DesktopApps.HasAppFor(ui));
    }

    [Fact]
    public void HasAppFor_TheProjectOfTheViewIsTheApp_IsTrue()
    {
        using TempDir dir = new();
        _ = dir.Write("Repo.sln");

        Assert.True(DesktopApps.HasAppFor(dir.Write("src/App/App.csproj", Project(App + Desktop))));
    }

    private static string Project(string content) => $"<Project>{content}</Project>";
}
