using AxView.Building;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class AppStyleSourcesTests
{
    private const string UsesUi = """<Project><ItemGroup><ProjectReference Include="../Ui/Ui.csproj" /></ItemGroup></Project>""";

    [Fact]
    public void Find_GivesTheIncludesOfTheMobileAppThatPointIntoTheLibrary()
    {
        using TempDir dir = new();
        string library = WriteLibrary(dir);
        _ = dir.Write("src/Mobile/Mobile.csproj", UsesUi);
        _ = dir.Write("src/Mobile/Broken.axaml", "<Application");
        _ = dir.Write("src/Mobile/MobileApp.axaml", """
            <Application RequestedThemeVariant="Dark">
              <ResourceInclude Source="avares://Mobile/Strings.axaml" />
              <ResourceInclude Source="avares://Ui/Colors.axaml" />
              <StyleInclude Source="avares://Ui/Theme.axaml" />
            </Application>
            """);

        AppStyleSources sources = AppStyleSources.Find(library);

        Assert.Equal(["avares://Ui/Theme.axaml"], sources.Styles);
        Assert.Equal(["avares://Ui/Colors.axaml"], sources.Resources);
        Assert.Equal("Dark", sources.ThemeVariant);
    }

    [Fact]
    public void Find_WithoutAnAppOfTheLibrary_GivesNothing()
    {
        using TempDir dir = new();
        string library = WriteLibrary(dir);
        _ = dir.Write("src/Other/Other.csproj", "<Project />");
        _ = dir.Write("src/Other/App.axaml", """<Application><StyleInclude Source="avares://Ui/Theme.axaml" /></Application>""");

        AppStyleSources sources = AppStyleSources.Find(library);

        Assert.Empty(sources.Styles);
    }

    [Fact]
    public void Find_WithTwoApps_PrefersTheAppWithIncludesOfTheLibrary()
    {
        using TempDir dir = new();
        string library = WriteLibrary(dir);
        _ = dir.Write("src/A.Tests/A.Tests.csproj", UsesUi);
        _ = dir.Write("src/A.Tests/TestApp.axaml", """<Application RequestedThemeVariant="Light" />""");
        _ = dir.Write("src/Mobile/Mobile.csproj", UsesUi);
        _ = dir.Write("src/Mobile/App.axaml", """<Application><StyleInclude Source="avares://Ui/Theme.axaml" /></Application>""");

        AppStyleSources sources = AppStyleSources.Find(library);

        Assert.Equal(["avares://Ui/Theme.axaml"], sources.Styles);
        Assert.Null(sources.ThemeVariant);
    }

    [Fact]
    public void Find_SkipsAnIncludeOfOneThemeVariant()
    {
        using TempDir dir = new();
        string library = WriteLibrary(dir);
        _ = dir.Write("src/Mobile/Mobile.csproj", UsesUi);
        _ = dir.Write("src/Mobile/App.axaml", """
            <Application xmlns="https://github.com/avaloniaui">
              <ResourceDictionary>
                <ResourceDictionary.ThemeDictionaries>
                  <ResourceInclude Source="avares://Ui/Dark.axaml" />
                </ResourceDictionary.ThemeDictionaries>
                <ResourceInclude Source="avares://Ui/Colors.axaml" />
              </ResourceDictionary>
            </Application>
            """);

        AppStyleSources sources = AppStyleSources.Find(library);

        Assert.Equal(["avares://Ui/Colors.axaml"], sources.Resources);
    }

    [Fact]
    public void Find_GivesAMergedResourceInclude()
    {
        using TempDir dir = new();
        string library = WriteLibrary(dir);
        _ = dir.Write("src/Mobile/Mobile.csproj", UsesUi);
        _ = dir.Write("src/Mobile/App.axaml", """
            <Application>
              <MergeResourceInclude Source="avares://Ui/Colors.axaml" />
              <ResourceInclude Source="avares://Ui/Sizes.axaml" />
            </Application>
            """);

        AppStyleSources sources = AppStyleSources.Find(library);

        Assert.Equal(["avares://Ui/Colors.axaml", "avares://Ui/Sizes.axaml"], sources.Resources);
    }

    private static string WriteLibrary(TempDir dir)
    {
        _ = dir.Write("Repo.sln");
        return dir.Write("src/Ui/Ui.csproj", "<Project />");
    }
}
