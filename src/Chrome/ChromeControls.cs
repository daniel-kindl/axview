using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;

namespace AxView.Chrome;

/// <summary>Creates the small controls that the AxView chrome uses in more than one window.</summary>
internal static class ChromeControls
{
    /// <summary>The space between the icon or the text of a flat button and its edge.</summary>
    public const double IconButtonPadding = ChromeStyle.SpacingMedium - ChromeStyle.SpacingExtraSmall;

    private const double SwitchWidth = 34;
    private const double SwitchHeight = 18;
    private const double SwitchKnobSize = 10;

    /// <summary>Creates an icon in the size of the view box of <see cref="ChromeIcons"/>.</summary>
    /// <param name="icon">The icon.</param>
    /// <returns>A new icon. It takes the foreground of its parent.</returns>
    public static PathIcon CreateIcon(ChromeIcon icon) =>
        new() { Width = ChromeIcons.Size, Height = ChromeIcons.Size, Data = ChromeIcons.CreateGeometry(icon) };

    /// <summary>Creates a button that shows only an icon. The tip tells the user what the button does.</summary>
    /// <param name="icon">The icon.</param>
    /// <param name="tip">The tooltip and the automation name.</param>
    /// <returns>A new button with no background. The theme shows a background on pointer over.</returns>
    public static Button CreateIconButton(ChromeIcon icon, string tip) => CreateIconButton<Button>(icon, tip);

    /// <summary>Creates a button that shows only an icon and stays pressed after a click.</summary>
    /// <param name="icon">The icon.</param>
    /// <param name="tip">The tooltip and the automation name.</param>
    /// <returns>A new button. The theme shows a background on pointer over and in the pressed state.</returns>
    public static ToggleButton CreateIconToggle(ChromeIcon icon, string tip) => CreateIconButton<ToggleButton>(icon, tip);

    /// <summary>Creates a vertical line between two groups of controls.</summary>
    /// <returns>A new separator. It takes its brush from the window resources.</returns>
    public static Border CreateSeparator()
    {
        Border separator = new() { Width = 1, Margin = new Thickness(ChromeStyle.SpacingMedium, ChromeStyle.SpacingSmall) };
        ChromeStyle.SetBrush(separator, Border.BackgroundProperty, ChromeStyle.BorderBrushKey);
        return separator;
    }

    /// <summary>Creates a button without a frame.</summary>
    /// <param name="content">The content, for example a text.</param>
    /// <returns>A new button with no background. The theme shows a background on pointer over.</returns>
    public static Button CreateFlatButton(Control content) => CreateFlatButton<Button>(content);

    /// <summary>Creates a switch for a value that is on or off. It has the same look in each theme.</summary>
    /// <returns>A new switch.</returns>
    public static ToggleButton CreateSwitch() =>
        new()
        {
            Template = new FuncControlTemplate<ToggleButton>((button, _) =>
            {
                Ellipse knob = new() { Width = SwitchKnobSize, Height = SwitchKnobSize, Margin = new Thickness(ChromeStyle.SpacingSmall, 0) };
                Border track = new()
                {
                    Width = SwitchWidth,
                    Height = SwitchHeight,
                    CornerRadius = new CornerRadius(SwitchHeight / 2),
                    BorderThickness = new Thickness(1),
                    Child = knob,
                };
                ShowState(button, isOn =>
                {
                    knob.HorizontalAlignment = isOn ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                    ChromeStyle.SetBrush(knob, Shape.FillProperty, isOn ? ChromeStyle.StatusForegroundBrushKey : ChromeStyle.MutedTextBrushKey);
                    ChromeStyle.SetBrush(track, Border.BackgroundProperty, isOn ? ChromeStyle.PrimaryBrushKey : ChromeStyle.FieldBrushKey);
                    ChromeStyle.SetBrush(track, Border.BorderBrushProperty, isOn ? ChromeStyle.PrimaryBrushKey : ChromeStyle.MutedTextBrushKey);
                });
                return track;
            }),
        };

    /// <summary>Creates one choice of a row of choices. The choices in the same panel are one group.</summary>
    /// <param name="text">The text of the choice.</param>
    /// <returns>A new choice. It has the same look in each theme.</returns>
    public static RadioButton CreateChoice(string text) =>
        new()
        {
            Content = text,
            Template = new FuncControlTemplate<RadioButton>((button, _) =>
            {
                TextBlock label = new() { Text = text };
                Border face = new()
                {
                    Padding = new Thickness(ChromeStyle.SpacingMedium, ChromeStyle.SpacingExtraSmall),
                    CornerRadius = new CornerRadius(ChromeStyle.CornerRadius - 1),
                    Child = label,
                };
                ShowState(button, isOn =>
                {
                    ChromeStyle.SetBrush(label, TextBlock.ForegroundProperty, isOn ? ChromeStyle.TextBrushKey : ChromeStyle.MutedTextBrushKey);
                    ChromeStyle.SetBrush(face, Border.BackgroundProperty, isOn ? ChromeStyle.SelectedRowBrushKey : ChromeStyle.FieldBrushKey);
                });
                return face;
            }),
        };

    private static void ShowState(ToggleButton button, Action<bool> show)
    {
        show(button.IsChecked == true);
        button.IsCheckedChanged += (_, _) => show(button.IsChecked == true);
    }

    private static TButton CreateIconButton<TButton>(ChromeIcon icon, string tip)
        where TButton : Button, new()
    {
        TButton button = CreateFlatButton<TButton>(CreateIcon(icon));
        ToolTip.SetTip(button, tip);
        AutomationProperties.SetName(button, tip);
        return button;
    }

    private static TButton CreateFlatButton<TButton>(Control content)
        where TButton : Button, new() =>
        new()
        {
            Content = content,
            Padding = new Thickness(IconButtonPadding),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(ChromeStyle.CornerRadius),
            VerticalAlignment = VerticalAlignment.Center,
            Classes = { ChromeControlStyles.IconButtonClass },
        };
}
