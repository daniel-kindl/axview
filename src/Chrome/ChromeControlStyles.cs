using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Styling;

namespace AxView.Chrome;

/// <summary>
/// Gives the controls of one part of the chrome the AxView look: flat, compact, and in the colors of <see cref="ChromeStyle"/>.
/// </summary>
/// <remarks>
/// The preview is in the same window as the chrome. Thus a part gets its own styles and resources. The window does not get them,
/// because they would change the preview.
/// The chrome theme can be Fluent or Simple. The resources change only Fluent, because Simple does not have these keys.
/// </remarks>
internal static class ChromeControlStyles
{
    /// <summary>The style class of a button that shows only an icon.</summary>
    public const string IconButtonClass = "axview-icon-button";

    /// <summary>The height of a control in the toolbar and of a row in the file list.</summary>
    public const double ControlHeight = 28;

    private const string PointerOver = ":pointerover";
    private const string Pressed = ":pressed";
    private const string Selected = ":selected";

    // The key of a Fluent brush, and the AxView brush that replaces it.
    private static readonly (string FluentKey, string Key)[] brushes =
    [
        ("AccentButtonBackground", ChromeStyle.PrimaryBrushKey),
        ("AccentButtonBackgroundPointerOver", ChromeStyle.PrimaryHoverBrushKey),
        ("AccentButtonBackgroundPressed", ChromeStyle.PrimaryHoverBrushKey),
        ("AccentButtonForeground", ChromeStyle.StatusForegroundBrushKey),
        ("AccentButtonForegroundPointerOver", ChromeStyle.StatusForegroundBrushKey),
        ("AccentButtonForegroundPressed", ChromeStyle.StatusForegroundBrushKey),
        ("ComboBoxForeground", ChromeStyle.TextBrushKey),
        ("ComboBoxBackgroundPointerOver", ChromeStyle.HoverBrushKey),
        ("ComboBoxBackgroundPressed", ChromeStyle.HoverBrushKey),
        ("ComboBoxDropDownGlyphForeground", ChromeStyle.MutedTextBrushKey),
        ("ComboBoxDropDownBackground", ChromeStyle.CardBrushKey),
        ("ComboBoxDropDownBorderBrush", ChromeStyle.BorderBrushKey),
        ("ComboBoxItemBackgroundPointerOver", ChromeStyle.HoverBrushKey),
        ("ComboBoxItemBackgroundPressed", ChromeStyle.HoverBrushKey),
        ("ComboBoxItemBackgroundSelected", ChromeStyle.SelectedRowBrushKey),
        ("ComboBoxItemBackgroundSelectedPointerOver", ChromeStyle.SelectedRowBrushKey),
        ("ComboBoxItemBackgroundSelectedPressed", ChromeStyle.SelectedRowBrushKey),
        ("TextControlBackground", ChromeStyle.FieldBrushKey),
        ("TextControlBackgroundPointerOver", ChromeStyle.FieldBrushKey),
        ("TextControlBackgroundFocused", ChromeStyle.FieldBrushKey),
        ("TextControlBorderBrush", ChromeStyle.BorderBrushKey),
        ("TextControlBorderBrushPointerOver", ChromeStyle.MutedTextBrushKey),
        ("TextControlBorderBrushFocused", ChromeStyle.AccentBrushKey),
        ("TextControlForeground", ChromeStyle.TextBrushKey),
        ("TextControlForegroundPointerOver", ChromeStyle.TextBrushKey),
        ("TextControlForegroundFocused", ChromeStyle.TextBrushKey),
        ("TextControlPlaceholderForeground", ChromeStyle.MutedTextBrushKey),
        ("TextControlPlaceholderForegroundPointerOver", ChromeStyle.MutedTextBrushKey),
        ("TextControlPlaceholderForegroundFocused", ChromeStyle.MutedTextBrushKey),
    ];

    /// <summary>Gives a part of the chrome the look. Its texts get the normal text color and size.</summary>
    /// <param name="part">The part, for example the toolbar. The preview must not be in it.</param>
    public static void Apply(Control part)
    {
        part.Resources.MergedDictionaries.Add(CreateResources());
        part.Styles.Add(CreateStyles());
        _ = part.SetValue(TextElement.FontSizeProperty, ChromeStyle.FontSizeBody);
        ChromeStyle.SetBrush(part, TextElement.ForegroundProperty, ChromeStyle.TextBrushKey);
    }

    private static ResourceDictionary CreateResources()
    {
        ResourceDictionary resources = ChromeStyle.CreateResources();
        resources["ControlContentThemeFontSize"] = ChromeStyle.FontSizeBody;
        resources["TextControlThemeMinHeight"] = ControlHeight;
        foreach (ThemeVariant variant in new[] { ThemeVariant.Light, ThemeVariant.Dark })
        {
            ResourceDictionary theme = (ResourceDictionary)resources.ThemeDictionaries[variant];
            foreach ((string fluentKey, string key) in brushes)
            {
                theme[fluentKey] = theme[key];
            }
        }

        return resources;
    }

    // A later style wins. Thus a selected row and a pressed toggle keep their color under the pointer.
    private static Styles CreateStyles() =>
    [
        new Style(selector => selector.OfType<ComboBox>())
        {
            Setters =
            {
                new Setter(Layoutable.MinHeightProperty, ControlHeight),
                new Setter(TemplatedControl.PaddingProperty, new Thickness(ChromeStyle.SpacingSmall, 0, 0, 0)),
                new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent),
                new Setter(TemplatedControl.BorderBrushProperty, Brushes.Transparent),
            },
        },
        new Style(selector => selector.OfType<NumericUpDown>())
        {
            Setters =
            {
                new Setter(Layoutable.MinHeightProperty, ControlHeight),
                new Setter(TemplatedControl.PaddingProperty, new Thickness(ChromeStyle.SpacingSmall)),
            },
        },

        // A value in a template wins against a style without a state. Thus the two styles below have a state.
        // Simple puts a margin around the text box of a number box, which makes the box too high, and puts the number at the top.
        new Style(selector => selector.OfType<NumericUpDown>().Template().OfType<TextBox>().Not(text => text.Class(":disabled")))
        {
            Setters =
            {
                new Setter(Layoutable.MarginProperty, default(Thickness)),
                new Setter(TextBox.VerticalContentAlignmentProperty, VerticalAlignment.Center),
            },
        },

        // The themes make the hint of an empty box too pale to read.
        new Style(selector => selector.OfType<TextBox>().Class(":empty").Template().OfType<TextBlock>())
        {
            Setters =
            {
                new Setter(Visual.OpacityProperty, 1.0),
                new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension(ChromeStyle.MutedTextBrushKey)),
            },
        },
        new Style(selector => selector.OfType<TextBox>())
        {
            Setters =
            {
                new Setter(Layoutable.MinHeightProperty, ControlHeight),
                new Setter(TemplatedControl.PaddingProperty, new Thickness(ChromeStyle.SpacingSmall, ChromeStyle.SpacingSmall)),
            },
        },
        new Style(selector => selector.OfType<ListBox>()) { Setters = { new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent) } },
        new Style(selector => selector.OfType<ListBoxItem>()) { Setters = { new Setter(TemplatedControl.PaddingProperty, default(Thickness)) } },
        CreateStateStyle(selector => Row(selector).Class(PointerOver), ChromeStyle.HoverBrushKey, ChromeStyle.TextBrushKey),
        CreateStateStyle(selector => Row(selector).Class(Pressed), ChromeStyle.HoverBrushKey, ChromeStyle.TextBrushKey),
        CreateStateStyle(selector => Row(selector).Class(Selected), ChromeStyle.SelectedRowBrushKey, ChromeStyle.TextBrushKey),
        CreateStateStyle(selector => Row(selector).Class(Selected).Class(PointerOver), ChromeStyle.SelectedRowBrushKey, ChromeStyle.TextBrushKey),
        CreateStateStyle(selector => Row(selector).Class(Selected).Class(Pressed), ChromeStyle.SelectedRowBrushKey, ChromeStyle.TextBrushKey),
        new Style(IconButton)
        {
            Setters = { new Setter(TemplatedControl.ForegroundProperty, new DynamicResourceExtension(ChromeStyle.MutedTextBrushKey)) },
        },
        CreateStateStyle(selector => IconButton(selector).Class(PointerOver), ChromeStyle.HoverBrushKey, ChromeStyle.TextBrushKey),
        CreateStateStyle(selector => IconButton(selector).Class(Pressed), ChromeStyle.HoverBrushKey, ChromeStyle.TextBrushKey),
        CreateStateStyle(selector => IconButton(selector).Class(":checked"), ChromeStyle.SelectedRowBrushKey, ChromeStyle.AccentBrushKey),
    ];

    private static Selector Row(Selector? selector) => selector.OfType<ListBoxItem>();

    private static Selector IconButton(Selector? selector) => selector.Is<Button>().Class(IconButtonClass);

    // Both themes set the colors of a state on the presenter in the template.
    private static Style CreateStateStyle(Func<Selector?, Selector> state, string backgroundKey, string foregroundKey) =>
        new(selector => state(selector).Template().OfType<ContentPresenter>())
        {
            Setters =
            {
                new Setter(ContentPresenter.BackgroundProperty, new DynamicResourceExtension(backgroundKey)),
                new Setter(ContentPresenter.ForegroundProperty, new DynamicResourceExtension(foregroundKey)),
            },
        };
}
