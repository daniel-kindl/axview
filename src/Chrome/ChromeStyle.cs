using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

using AxView.Protocol;

namespace AxView.Chrome;

/// <summary>The style set of the AxView chrome: a spacing scale, font sizes, a corner radius, and theme brushes.</summary>
/// <remarks>
/// The chrome theme can be Fluent or Simple. The two themes have different resource keys.
/// Thus the style set defines its own brushes for the light and the dark variant.
/// </remarks>
/// <example>
/// <code>
/// Resources.MergedDictionaries.Add(ChromeStyle.CreateResources());
/// ChromeStyle.SetBrush(statusBar, Border.BorderBrushProperty, ChromeStyle.BorderBrushKey);
/// </code>
/// </example>
internal static class ChromeStyle
{
    /// <summary>The smallest space, for example between a label and its control.</summary>
    public const double SpacingExtraSmall = 2;

    /// <summary>A small space, for example between the lines of a row.</summary>
    public const double SpacingSmall = 4;

    /// <summary>The default space between controls.</summary>
    public const double SpacingMedium = 8;

    /// <summary>A large space, for example inside a panel.</summary>
    public const double SpacingLarge = 12;

    /// <summary>The space at the edge of a window.</summary>
    public const double SpacingExtraLarge = 24;

    /// <summary>The font size of secondary text, for example a folder or a badge.</summary>
    public const double FontSizeSmall = 11;

    /// <summary>The font size of dense text, for example the status bar and the error text.</summary>
    public const double FontSizeNormal = 12;

    /// <summary>The font size of the controls and the rows of the preview window.</summary>
    public const double FontSizeBody = 13;

    /// <summary>The font size of a window heading.</summary>
    public const double FontSizeHeading = 18;

    /// <summary>The font size of the app name on the start page.</summary>
    public const double FontSizeTitle = 22;

    /// <summary>The corner radius of a badge, a card, or a panel.</summary>
    public const double CornerRadius = 4;

    /// <summary>The corner radius of a pill, for example the DataContext badge. It is half the height of a badge.</summary>
    public const double PillCornerRadius = 9;

    /// <summary>The resource key of the background brush of the preview window.</summary>
    public const string WindowBrushKey = "AxView.Chrome.WindowBrush";

    /// <summary>The resource key of the brush of normal text.</summary>
    public const string TextBrushKey = "AxView.Chrome.TextBrush";

    /// <summary>The resource key of the background brush of a text field.</summary>
    public const string FieldBrushKey = "AxView.Chrome.FieldBrush";

    /// <summary>The resource key of the background brush of a row or a button under the pointer.</summary>
    public const string HoverBrushKey = "AxView.Chrome.HoverBrush";

    /// <summary>The resource key of the brush of a separator line or a border.</summary>
    public const string BorderBrushKey = "AxView.Chrome.BorderBrush";

    /// <summary>The resource key of the brush of secondary text.</summary>
    public const string MutedTextBrushKey = "AxView.Chrome.MutedTextBrush";

    /// <summary>The resource key of the AxView accent brush.</summary>
    public const string AccentBrushKey = "AxView.Chrome.AccentBrush";

    /// <summary>The resource key of the background brush of a primary button. Its text is white.</summary>
    public const string PrimaryBrushKey = "AxView.Chrome.PrimaryBrush";

    /// <summary>The resource key of the background brush of a primary button under the pointer.</summary>
    public const string PrimaryHoverBrushKey = "AxView.Chrome.PrimaryHoverBrush";

    /// <summary>The resource key of the background brush of a selected row or a pressed toggle. The accent stays visible on it.</summary>
    public const string SelectedRowBrushKey = "AxView.Chrome.SelectedRowBrush";

    /// <summary>The resource key of the brush of a warning, as text or as a fill.</summary>
    public const string WarningBrushKey = "AxView.Chrome.WarningBrush";

    /// <summary>The resource key of the brush of an error, as text or as a fill.</summary>
    public const string ErrorBrushKey = "AxView.Chrome.ErrorBrush";

    /// <summary>The resource key of the background brush of the error panel.</summary>
    public const string ErrorPanelBrushKey = "AxView.Chrome.ErrorPanelBrush";

    /// <summary>The resource key of the neutral brush of the backdrop around the preview.</summary>
    public const string StageBrushKey = "AxView.Chrome.StageBrush";

    /// <summary>The resource key of the background brush of a card, for example a preview with a size.</summary>
    public const string CardBrushKey = "AxView.Chrome.CardBrush";

    /// <summary>The resource key of the brush of text on a warning or an error fill.</summary>
    public const string StatusForegroundBrushKey = "AxView.Chrome.StatusForegroundBrush";

    /// <summary>Gets the font family of monospace text, for example an error or a build line.</summary>
    public static FontFamily Monospace { get; } = new("Cascadia Mono, Consolas, Menlo, DejaVu Sans Mono, monospace");

    /// <summary>Gets the shadow of a card, for example the preview card.</summary>
    public static BoxShadows CardShadow { get; } = new(new BoxShadow { OffsetY = 2, Blur = 12, Color = Color.FromArgb(0x40, 0, 0, 0) });

    /// <summary>Creates the theme brushes. Each window needs its own instance, because a dictionary has one owner.</summary>
    /// <returns>A dictionary with a light and a dark theme dictionary.</returns>
    public static ResourceDictionary CreateResources() =>
        new()
        {
            ThemeDictionaries =
            {
                [ThemeVariant.Light] = new ResourceDictionary
                {
                    [WindowBrushKey] = CreateBrush("#F7F7F8"),
                    [TextBrushKey] = CreateBrush("#1B1C20"),
                    [FieldBrushKey] = CreateBrush("#FFFFFF"),
                    [HoverBrushKey] = CreateBrush("#E9EAED"),
                    [BorderBrushKey] = CreateBrush("#D3D5DA"),
                    [MutedTextBrushKey] = CreateBrush("#5C606B"),
                    [AccentBrushKey] = CreateBrush("#1D5FBF"),
                    [PrimaryBrushKey] = CreateBrush("#1D5FBF"),
                    [PrimaryHoverBrushKey] = CreateBrush("#174E9F"),
                    [SelectedRowBrushKey] = CreateBrush("#D8E6F8"),
                    [WarningBrushKey] = CreateBrush("#9D5D00"),
                    [ErrorBrushKey] = CreateBrush("#A92A17"),
                    [ErrorPanelBrushKey] = CreateBrush("#FCE6E2"),
                    [StageBrushKey] = CreateBrush("#E9EAED"),
                    [CardBrushKey] = CreateBrush("#FFFFFF"),
                    [StatusForegroundBrushKey] = CreateBrush("#FFFFFF"),
                },
                [ThemeVariant.Dark] = new ResourceDictionary
                {
                    [WindowBrushKey] = CreateBrush("#1E1F23"),
                    [TextBrushKey] = CreateBrush("#E8E9EC"),
                    [FieldBrushKey] = CreateBrush("#141519"),
                    [HoverBrushKey] = CreateBrush("#2B2D33"),
                    [BorderBrushKey] = CreateBrush("#36383F"),
                    [MutedTextBrushKey] = CreateBrush("#A6A9B2"),
                    [AccentBrushKey] = CreateBrush("#7CC4FF"),
                    [PrimaryBrushKey] = CreateBrush("#1D5FBF"),
                    [PrimaryHoverBrushKey] = CreateBrush("#174E9F"),
                    [SelectedRowBrushKey] = CreateBrush("#1B3F66"),
                    [WarningBrushKey] = CreateBrush("#A86500"),
                    [ErrorBrushKey] = CreateBrush("#FF9A8A"),
                    [ErrorPanelBrushKey] = CreateBrush("#3A1F1D"),
                    [StageBrushKey] = CreateBrush("#141519"),
                    [CardBrushKey] = CreateBrush("#2B2D33"),
                    [StatusForegroundBrushKey] = CreateBrush("#FFFFFF"),
                },
            },
        };

    /// <summary>Gives the theme variant of an AxView window.</summary>
    /// <param name="theme">The selection of the user.</param>
    /// <returns>The variant. It follows the system for <see cref="PreviewTheme.Default"/>.</returns>
    public static ThemeVariant VariantOf(PreviewTheme theme) =>
        theme switch
        {
            PreviewTheme.Light => ThemeVariant.Light,
            PreviewTheme.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };

    /// <summary>Binds a brush property of a chrome element to a theme brush. The brush follows the theme variant.</summary>
    /// <param name="element">The chrome element. It finds the brush in the resources of its window.</param>
    /// <param name="property">The brush property, for example <see cref="Border.BorderBrushProperty"/>.</param>
    /// <param name="key">The resource key, for example <see cref="BorderBrushKey"/>.</param>
    public static void SetBrush(StyledElement element, AvaloniaProperty property, string key) =>
        _ = element.Bind(property, element.GetResourceObservable(key));

    private static SolidColorBrush CreateBrush(string color) => new(Color.Parse(color));
}
