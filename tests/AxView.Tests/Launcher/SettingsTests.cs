using AxView.Protocol;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class SettingsTests
{
    [Fact]
    public void Load_ReadsTheSettingsThatSaveWrites()
    {
        using TempDir dir = new();
        string file = Path.Combine(dir.Path, "sub", "settings.json");
        Settings settings = new()
        {
            RecentFiles = ["/src/Ui/Views/Main.axaml"],
            Window = new WindowPlacement(WindowMode.Maximized, 10, 20, 1000, 700),
            Theme = PreviewTheme.Dark,
            Size = new PreviewSize(PreviewSizePreset.Custom, 500, 300),
            ViewModels = new Dictionary<string, string> { ["/src/Ui/Views/Main.axaml"] = "Ui.ViewModels.MainViewModel" },
            IsSidebarCollapsed = true,
        };

        settings.Save(file);
        Settings loaded = Settings.Load(file);

        Assert.Equal(settings.RecentFiles, loaded.RecentFiles);
        Assert.Equal(settings.Window, loaded.Window);
        Assert.Equal(PreviewTheme.Dark, loaded.Theme);
        Assert.Equal(settings.Size, loaded.Size);
        Assert.Equal(settings.ViewModels, loaded.ViewModels);
        Assert.True(loaded.IsSidebarCollapsed);
    }

    [Fact]
    public void Save_WritesTheEnumValuesAsNames()
    {
        using TempDir dir = new();
        string file = Path.Combine(dir.Path, "settings.json");

        (Settings.Default with { Theme = PreviewTheme.Light }).Save(file);

        Assert.Contains("\"Light\"", File.ReadAllText(file), StringComparison.Ordinal);
    }

    [Fact]
    public void Load_GivesTheDefaultsWhenTheFileIsMissing()
    {
        using TempDir dir = new();

        Settings loaded = Settings.Load(Path.Combine(dir.Path, "settings.json"));

        AssertDefault(loaded);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{ \"Theme\": \"Purple\" }")]
    public void Load_GivesTheDefaultsWhenTheFileIsNotValid(string json)
    {
        using TempDir dir = new();

        Settings loaded = Settings.Load(dir.Write("settings.json", json));

        AssertDefault(loaded);
    }

    [Fact]
    public void Load_GivesTheDefaultForEachMissingValue()
    {
        using TempDir dir = new();

        Settings loaded = Settings.Load(dir.Write("settings.json", "{ \"Theme\": \"Dark\", \"RecentFiles\": null, \"Size\": null, \"ViewModels\": null }"));

        Assert.Equal(PreviewTheme.Dark, loaded.Theme);
        Assert.Empty(loaded.RecentFiles);
        Assert.Null(loaded.Window);
        Assert.Equal(PreviewSize.Fit, loaded.Size);
        Assert.Empty(loaded.ViewModels);
    }

    [Fact]
    public void Load_ReadsTheZoomAndStayOnTopThatSaveWrites()
    {
        using TempDir dir = new();
        string file = Path.Combine(dir.Path, "settings.json");

        (Settings.Default with { Zoom = 150, IsStayOnTop = true, WindowTheme = PreviewTheme.Dark }).Save(file);
        Settings loaded = Settings.Load(file);

        Assert.Equal(150, loaded.Zoom);
        Assert.True(loaded.IsStayOnTop);
        Assert.Equal(PreviewTheme.Dark, loaded.WindowTheme);
    }

    [Theory]
    [InlineData("""{ "Zoom": "bad", "Theme": "Dark", "Theme": "Light" }""", "Light")]
    [InlineData("""{ "Zoom": "bad", "ViewModels": { "/a": "A", "/a": "B" }, "Theme": "Dark" }""", "Dark")]
    [InlineData("""[ "Theme" ]""", "Default")]
    public void Load_WithAWrongValueAndARepeatedName_TakesTheLastValue(string json, string theme)
    {
        using TempDir dir = new();

        Settings settings = Settings.Load(dir.Write("settings.json", json));

        Assert.Equal(Enum.Parse<PreviewTheme>(theme), settings.Theme);
        Assert.Equal(Settings.DefaultZoom, settings.Zoom);
    }

    [Fact]
    public void Load_WithAWrongValue_KeepsTheOtherValues()
    {
        using TempDir dir = new();
        string file = dir.Write("settings.json", """{ "Zoom": 150.5, "Theme": "Purple", "IsStayOnTop": true, "RecentFiles": [ "/a.axaml" ] }""");

        Settings settings = Settings.Load(file);

        Assert.Equal(Settings.DefaultZoom, settings.Zoom);
        Assert.Equal(PreviewTheme.Default, settings.Theme);
        Assert.True(settings.IsStayOnTop);
        Assert.Equal(["/a.axaml"], settings.RecentFiles);
    }

    [Fact]
    public void Load_GivesTheRealSize_WhenAnOldFileHasNoZoom()
    {
        using TempDir dir = new();

        Settings loaded = Settings.Load(dir.Write("settings.json", "{ \"Theme\": \"Dark\" }"));

        Assert.Equal(Settings.DefaultZoom, loaded.Zoom);
        Assert.False(loaded.IsStayOnTop);
        Assert.Equal(PreviewTheme.Default, loaded.WindowTheme);
    }

    [Fact]
    public void Load_ReadsTheDesignModeSwitchThatTheUserSetsInTheFile()
    {
        using TempDir dir = new();
        string file = dir.Write("settings.json", "{ \"SetDesignMode\": true }");

        Assert.True(Settings.Load(file).SetDesignMode);
    }

    private static void AssertDefault(Settings settings)
    {
        Assert.Empty(settings.RecentFiles);
        Assert.Null(settings.Window);
        Assert.Equal(PreviewTheme.Default, settings.Theme);
        Assert.Equal(PreviewSize.Fit, settings.Size);
        Assert.Empty(settings.ViewModels);
        Assert.False(settings.SetDesignMode);
    }
}
