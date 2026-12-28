using AxView.Picker;
using AxView.Protocol;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class RecentFilesTests
{
    [Fact]
    public void Add_PutsTheFileFirst()
    {
        using TempDir dir = new();
        RecentFiles recent = new(Path.Combine(dir.Path, "settings.json"));

        recent.Add("a.axaml");
        recent.Add("b.axaml");

        Assert.Equal([Path.GetFullPath("b.axaml"), Path.GetFullPath("a.axaml")], PathsOf(recent));
    }

    [Fact]
    public void Add_MovesAKnownFileToTheTopWithoutADuplicate()
    {
        using TempDir dir = new();
        RecentFiles recent = new(Path.Combine(dir.Path, "settings.json"));

        recent.Add("a.axaml");
        recent.Add("b.axaml");
        recent.Add("a.axaml");

        Assert.Equal([Path.GetFullPath("a.axaml"), Path.GetFullPath("b.axaml")], PathsOf(recent));
    }

    [Fact]
    public void Add_FileWithOtherCase_FollowsTheRuleOfTheOperatingSystem()
    {
        using TempDir dir = new();
        RecentFiles recent = new(Path.Combine(dir.Path, "settings.json"));

        recent.Add("a.axaml");
        recent.Add("A.axaml");

        Assert.Equal(OperatingSystem.IsLinux() ? 2 : 1, recent.Files.Count);
    }

    [Fact]
    public void Add_KeepsOnlyTheNewestFiles()
    {
        using TempDir dir = new();
        RecentFiles recent = new(Path.Combine(dir.Path, "settings.json"));

        for (int i = 0; i < RecentFiles.Capacity + 5; i++)
        {
            recent.Add($"{i}.axaml");
        }

        Assert.Equal(RecentFiles.Capacity, recent.Files.Count);
        Assert.Equal(Path.GetFullPath($"{RecentFiles.Capacity + 4}.axaml"), recent.Files[0].Path);
    }

    [Fact]
    public void Files_SurviveANewInstance()
    {
        using TempDir dir = new();
        string store = Path.Combine(dir.Path, "sub", "settings.json");
        new RecentFiles(store).Add("a.axaml");

        RecentFiles reloaded = new(store);

        Assert.Equal([Path.GetFullPath("a.axaml")], PathsOf(reloaded));
    }

    [Fact]
    public void Files_AreEmptyWhenTheStoreIsCorrupt()
    {
        using TempDir dir = new();
        string store = dir.Write("settings.json", "{ not json");

        Assert.Empty(new RecentFiles(store).Files);
    }

    [Fact]
    public void Add_KeepsTheOtherSettings()
    {
        using TempDir dir = new();
        string store = Path.Combine(dir.Path, "settings.json");
        (Settings.Default with { Theme = PreviewTheme.Dark }).Save(store);

        new RecentFiles(store).Add("a.axaml");

        Assert.Equal(PreviewTheme.Dark, Settings.Load(store).Theme);
    }

    [Fact]
    public void Add_KeepsTheDay_AlsoForTheNextStart()
    {
        using TempDir dir = new();
        string store = Path.Combine(dir.Path, "settings.json");
        DateOnly before = DateOnly.FromDateTime(DateTime.Now);

        new RecentFiles(store).Add("a.axaml");

        DateOnly? opened = Assert.Single(new RecentFiles(store).Files).Opened;
        Assert.InRange(Assert.NotNull(opened), before, DateOnly.FromDateTime(DateTime.Now));
    }

    [Fact]
    public void Files_OfAnOlderVersion_HaveNoDay()
    {
        using TempDir dir = new();
        string store = dir.Write("settings.json", """{ "RecentFiles": [ "/src/Main.axaml" ] }""");

        Assert.Equal(new RecentFile("/src/Main.axaml", null), Assert.Single(new RecentFiles(store).Files));
    }

    private static IEnumerable<string> PathsOf(RecentFiles recent) => recent.Files.Select(file => file.Path);
}
