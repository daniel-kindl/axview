using AxView.Resolution;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class StartViewTests
{
    private const string View = "<UserControl xmlns=\"https://github.com/avaloniaui\" />";

    [Theory]
    [InlineData("MainView.axaml", "Views/MainView.axaml", "Views/MainWindow.axaml", "Views/AView.axaml")]
    [InlineData("MainWindow.axaml", "MainWindow.axaml", "AView.axaml")]
    [InlineData("AView.axaml", "AView.axaml", "BView.axaml", "Deep/AAView.axaml")]
    public void Find_GivesTheMainViewThenTheFirstView(string expected, params string[] files)
    {
        using TempDir dir = new();
        foreach (string file in files)
        {
            _ = dir.Write($"src/App/{file}", View);
        }

        Assert.Equal(expected, Path.GetFileName(StartView.Find(dir.Path, [])));
    }

    [Fact]
    public void Find_PrefersTheLastOpenedViewOfTheFolder()
    {
        using TempDir dir = new();
        _ = dir.Write("App/MainView.axaml", View);
        string older = dir.Write("App/Older.axaml", View);
        string last = dir.Write("App/Last.axaml", View);

        string? view = StartView.Find(Path.Combine(dir.Path, "App"), ["/other/project/Main.axaml", Path.Combine(dir.Path, "App", "Gone.axaml"), last, older]);

        Assert.Equal(last, view);
    }

    [Fact]
    public void Find_SkipsFilesThatAreNoViewAndTheBuildOutput()
    {
        using TempDir dir = new();
        _ = dir.Write("App.axaml", "<Application />");
        _ = dir.Write("Colors.axaml", "<ResourceDictionary />");
        _ = dir.Write("Buttons.axaml", "<!-- The buttons --><Styles />");
        _ = dir.Write("Broken.axaml", "<UserControl");
        _ = dir.Write("Empty.axaml", string.Empty);
        _ = dir.Write("bin/Debug/MainView.axaml", View);
        _ = dir.Write(".cache/MainView.axaml", View);

        Assert.Null(StartView.Find(dir.Path, []));

        string view = dir.Write("Pages/Settings.axaml", View);

        Assert.Equal(view, StartView.Find(dir.Path, []));
    }

    [Theory]
    [InlineData("App.csproj", true)]
    [InlineData("App.sln", true)]
    [InlineData("App.slnx", true)]
    [InlineData("notes.txt", false)]
    public void FindInProjectFolder_NeedsAProjectOrASolutionInTheFolder(string file, bool isFound)
    {
        using TempDir dir = new();
        _ = dir.Write(file);
        string view = dir.Write("Views/MainView.axaml", View);

        Assert.Equal(isFound ? view : null, StartView.FindInProjectFolder(dir.Path, []));
    }
}
