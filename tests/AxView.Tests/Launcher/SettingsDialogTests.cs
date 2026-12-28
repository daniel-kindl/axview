using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.Threading;

using AxView.Chrome;
using AxView.Picker;
using AxView.Protocol;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class SettingsDialogTests
{
    [AvaloniaTheory]
    [InlineData("Light", true, false)]
    [InlineData("Default", false, true)]
    public void AddTo_WithoutAChange_GivesTheShownValues(string theme, bool runAppStartup, bool setDesignMode)
    {
        Settings settings = new() { WindowTheme = Enum.Parse<PreviewTheme>(theme), RunAppStartup = runAppStartup, SetDesignMode = setDesignMode, Zoom = 150 };

        Settings result = new SettingsDialog(settings).AddTo(Settings.Default with { Zoom = 200 });

        Assert.Equal(settings.WindowTheme, result.WindowTheme);
        Assert.Equal(runAppStartup, result.RunAppStartup);
        Assert.Equal(setDesignMode, result.SetDesignMode);
        Assert.Equal(200, result.Zoom);
    }

    [AvaloniaFact]
    public void LauncherWindow_SavesEachChangeOfTheSettings_AndKeepsTheOtherValues()
    {
        using TempDir dir = new();
        string file = dir.Write("settings.json", """{ "Zoom": 150 }""");
        LauncherWindow window = new(new RecentFiles(file));
        window.Show();

        Button button = window.GetLogicalDescendants().OfType<Button>().Single(b => Equals(ToolTip.GetTip(b), "Settings"));
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        SettingsDialog dialog = Assert.IsType<SettingsDialog>(Assert.Single(window.OwnedWindows));
        dialog.GetLogicalDescendants().OfType<ComboBox>().Single().SelectedItem = "Dark";
        foreach (CheckBox box in dialog.GetLogicalDescendants().OfType<CheckBox>())
        {
            box.IsChecked = true;
        }

        ThemeVariant? variant = window.RequestedThemeVariant;
        ThemeVariant? dialogVariant = dialog.RequestedThemeVariant;
        dialog.Close();
        Dispatcher.UIThread.RunJobs();
        window.Close();

        Settings saved = Settings.Load(file);
        Assert.Equal(PreviewTheme.Dark, saved.WindowTheme);
        Assert.True(saved.RunAppStartup);
        Assert.True(saved.SetDesignMode);
        Assert.Equal(150, saved.Zoom);
        Assert.Equal(ThemeVariant.Dark, variant);
        Assert.Equal(ThemeVariant.Dark, dialogVariant);
    }

    [AvaloniaFact]
    public void ShowOver_TakesTheVariantOfTheOwner()
    {
        Window owner = new() { RequestedThemeVariant = ThemeVariant.Dark };
        owner.Show();
        AboutDialog dialog = new(new AboutInfo("1.2.3", new DateOnly(2026, 10, 2), "11.3.22"));

        _ = dialog.ShowOver(owner);
        ThemeVariant? variant = dialog.RequestedThemeVariant;
        dialog.Close();
        owner.Close();

        Assert.Equal(ThemeVariant.Dark, variant);
    }
}
