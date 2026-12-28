using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Styling;

using AxView.Chrome;
using AxView.Picker;
using AxView.Protocol;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class SettingsPanelTests
{
    private static readonly AboutInfo info = new("1.2.3", new DateOnly(2026, 10, 2), "11.3.22");

    [AvaloniaFact]
    public void Panel_ShowsTheVersionTheBuildDateAndTheAvaloniaVersion()
    {
        SettingsPanel panel = new(info);

        string[] texts = [.. panel.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? string.Empty)];
        Assert.Contains(texts, t => t.Contains("1.2.3", StringComparison.Ordinal));
        Assert.Contains(texts, t => t.Contains("2026-10-02", StringComparison.Ordinal));
        Assert.Contains(texts, t => t.Contains("11.3.22", StringComparison.Ordinal));
    }

    [AvaloniaTheory]
    [InlineData("Light", true, false)]
    [InlineData("Dark", true, true)]
    [InlineData("Default", false, true)]
    public void Show_ShowsTheValues_AndIsNoChange(string theme, bool runAppStartup, bool setDesignMode)
    {
        Settings settings = new() { WindowTheme = Enum.Parse<PreviewTheme>(theme), RunAppStartup = runAppStartup, SetDesignMode = setDesignMode };
        SettingsPanel panel = new(info);
        int changes = 0;
        panel.Changed += (_, _) => changes++;

        panel.Show(settings);

        Assert.Equal(0, changes);
        Assert.Equal(settings.WindowTheme, panel.WindowTheme);
        Assert.Equal([runAppStartup, setDesignMode], SwitchesOf(panel).Select(button => button.IsChecked));
    }

    [AvaloniaFact]
    public void LauncherWindow_SavesEachChangeOfTheSettings_AndKeepsTheOtherValues()
    {
        using TempDir dir = new();
        string file = dir.Write("settings.json", """{ "Zoom": 150 }""");
        LauncherWindow window = new(new RecentFiles(file));
        window.Show();
        SettingsPanel panel = window.GetLogicalDescendants().OfType<SettingsPanel>().Single();
        int changes = 0;
        panel.Changed += (_, _) => changes++;

        window.GetLogicalDescendants().OfType<ToggleButton>().Single(b => Equals(ToolTip.GetTip(b), "Settings")).IsChecked = true;
        bool isShown = panel.IsVisible;
        panel.GetLogicalDescendants().OfType<RadioButton>().Single(choice => choice.Content is "Dark").IsChecked = true;
        foreach (ToggleButton button in SwitchesOf(panel))
        {
            button.IsChecked = true;
        }

        ThemeVariant? variant = window.RequestedThemeVariant;
        window.Close();

        Settings saved = Settings.Load(file);
        Assert.True(isShown);
        Assert.Equal(3, changes);
        Assert.Equal((PreviewTheme.Dark, true, true, 150), (saved.WindowTheme, saved.RunAppStartup, saved.SetDesignMode, saved.Zoom));
        Assert.Equal(ThemeVariant.Dark, variant);
    }

    [AvaloniaFact]
    public void LauncherWindow_KeepsAValueThatAnotherWindowSaved()
    {
        using TempDir dir = new();
        string file = dir.Write("settings.json", "{}");
        LauncherWindow window = new(new RecentFiles(file));
        window.Show();
        SettingsPanel panel = window.GetLogicalDescendants().OfType<SettingsPanel>().Single();
        (Settings.Default with { RunAppStartup = true }).Save(file);

        ThemeOf(panel, "Dark").IsChecked = true;
        window.Close();

        Settings saved = Settings.Load(file);
        Assert.Equal((PreviewTheme.Dark, true), (saved.WindowTheme, saved.RunAppStartup));
    }

    [AvaloniaFact]
    public void LauncherWindow_OpensTheSettings_WithTheThemeThatAnotherWindowSaved()
    {
        using TempDir dir = new();
        string file = dir.Write("settings.json", """{ "WindowTheme": "Light" }""");
        LauncherWindow window = new(new RecentFiles(file));
        window.Show();
        (Settings.Default with { WindowTheme = PreviewTheme.Dark }).Save(file);

        window.KeyPress(Key.OemComma, RawInputModifiers.Control, PhysicalKey.None, null);
        ThemeVariant? variant = window.RequestedThemeVariant;
        bool? isDarkChecked = ThemeOf(window.GetLogicalDescendants().OfType<SettingsPanel>().Single(), "Dark").IsChecked;
        window.Close();

        Assert.True(isDarkChecked);
        Assert.Equal(ThemeVariant.Dark, variant);
    }

    // The path of the settings file is a folder. Thus each write fails on every system.
    [AvaloniaFact]
    public void LauncherWindow_WithASettingsFileThatItCannotWrite_StillChangesTheTheme()
    {
        using TempDir dir = new();
        LauncherWindow window = new(new RecentFiles(dir.Path));
        window.Show();

        ThemeOf(window.GetLogicalDescendants().OfType<SettingsPanel>().Single(), "Dark").IsChecked = true;
        ThemeVariant? variant = window.RequestedThemeVariant;
        window.Close();

        Assert.Equal(ThemeVariant.Dark, variant);
    }

    [AvaloniaFact]
    public void LauncherWindow_CtrlCommaTogglesTheSettings_AndEscapeClosesThem()
    {
        using TempDir dir = new();
        LauncherWindow window = new(new RecentFiles(dir.Write("settings.json", "{}")));
        window.Show();
        SettingsPanel panel = window.GetLogicalDescendants().OfType<SettingsPanel>().Single();
        List<bool> shown = [];

        foreach ((Key key, RawInputModifiers modifiers) in new[]
        {
            (Key.OemComma, RawInputModifiers.Control),
            (Key.OemComma, RawInputModifiers.Control),
            (Key.OemComma, RawInputModifiers.Control),
            (Key.Escape, RawInputModifiers.None),
        })
        {
            window.KeyPress(key, modifiers, PhysicalKey.None, null);
            shown.Add(panel.IsVisible);
        }

        window.Close();

        Assert.Equal([true, false, true, false], shown);
    }

    private static RadioButton ThemeOf(SettingsPanel panel, string name) =>
        panel.GetLogicalDescendants().OfType<RadioButton>().Single(choice => Equals(choice.Content, name));

    private static IEnumerable<ToggleButton> SwitchesOf(SettingsPanel panel) =>
        panel.GetLogicalDescendants().OfType<ToggleButton>().Where(button => button is not RadioButton);
}
