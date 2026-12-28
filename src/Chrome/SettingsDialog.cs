using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;

using AxView.Protocol;

namespace AxView.Chrome;

/// <summary>A dialog for the settings that have no control in the toolbar. The launcher and the preview window use it.</summary>
/// <remarks>Each change applies at once. The window that shows the dialog saves the values.</remarks>
internal sealed class SettingsDialog : ChromeDialog
{
    // The order of PreviewTheme. Its default is the variant of the system here.
    private static readonly string[] themeNames = ["System", "Light", "Dark"];

    private readonly ComboBox windowTheme = new() { ItemsSource = themeNames, VerticalAlignment = VerticalAlignment.Center };
    private readonly CheckBox runAppStartup = new() { Content = "Run the startup code of the app" };
    private readonly CheckBox setDesignMode = new() { Content = "Turn on design mode" };

    /// <summary>Makes the dialog.</summary>
    /// <param name="settings">The settings to show.</param>
    public SettingsDialog(Settings settings)
        : base("Settings")
    {
        const string WindowThemeLabel = "Window theme";
        windowTheme.SelectedIndex = (int)settings.WindowTheme;
        runAppStartup.IsChecked = settings.RunAppStartup;
        setDesignMode.IsChecked = settings.SetDesignMode;
        AutomationProperties.SetName(windowTheme, WindowThemeLabel);
        ToolTip.SetTip(runAppStartup, "OnFrameworkInitializationCompleted");
        ToolTip.SetTip(setDesignMode, "Design.IsDesignMode");

        windowTheme.SelectionChanged += (_, _) => OnChanged();
        runAppStartup.IsCheckedChanged += (_, _) => OnChanged();
        setDesignMode.IsCheckedChanged += (_, _) => OnChanged();

        SetBody(new StackPanel
        {
            Spacing = ChromeStyle.SpacingMedium,
            Children =
            {
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = ChromeStyle.SpacingLarge,
                    Children = { new TextBlock { Text = WindowThemeLabel, VerticalAlignment = VerticalAlignment.Center }, windowTheme },
                },
                runAppStartup,
                setDesignMode,
            },
        });
    }

    /// <summary>Occurs after the user changed a value.</summary>
    public event EventHandler? Changed;

    /// <summary>Gives settings the values of the dialog. The other values stay.</summary>
    /// <param name="settings">The settings to change.</param>
    public Settings AddTo(Settings settings) =>
        settings with
        {
            WindowTheme = (PreviewTheme)windowTheme.SelectedIndex,
            RunAppStartup = runAppStartup.IsChecked == true,
            SetDesignMode = setDesignMode.IsChecked == true,
        };

    private void OnChanged()
    {
        RequestedThemeVariant = ChromeStyle.VariantOf((PreviewTheme)windowTheme.SelectedIndex);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
