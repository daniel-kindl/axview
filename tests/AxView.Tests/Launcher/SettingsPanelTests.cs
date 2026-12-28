using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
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
    public void Show_IsNoChange_AndAddToGivesTheShownValues(string theme, bool runAppStartup, bool setDesignMode)
    {
        Settings settings = new() { WindowTheme = Enum.Parse<PreviewTheme>(theme), RunAppStartup = runAppStartup, SetDesignMode = setDesignMode };
        SettingsPanel panel = new(info);
        int changes = 0;
        panel.Changed += (_, _) => changes++;

        panel.Show(settings);
        Settings result = panel.AddTo(Settings.Default with { Zoom = 200 });

        Assert.Equal(0, changes);
        Assert.Equal((settings.WindowTheme, runAppStartup, setDesignMode, 200), (result.WindowTheme, result.RunAppStartup, result.SetDesignMode, result.Zoom));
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
        foreach (ToggleButton button in panel.GetLogicalDescendants().OfType<ToggleButton>().Where(button => button is not RadioButton))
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
}
