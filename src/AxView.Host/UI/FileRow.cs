using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

using AxView.Chrome;

namespace AxView.Host.UI;

/// <summary>One row of the file list: the kind icon, the title, and a mark for a file that does not load.</summary>
/// <remarks>The row has an accent bar at the left edge. <see cref="CreateSelectionStyles"/> shows it for the selected row.</remarks>
internal sealed class FileRow : DockPanel
{
    private const string SelectionBarClass = "axview-selection-bar";
    private const double SelectionBarWidth = 3;
    private const string ErrorMark = "Error";

    private readonly TextBlock error = new()
    {
        Text = ErrorMark,
        FontSize = ChromeStyle.FontSizeSmall,
        VerticalAlignment = VerticalAlignment.Center,
    };

    /// <summary>Shows the entry.</summary>
    /// <param name="entry">The entry of the file list.</param>
    public FileRow(FileListEntry entry)
    {
        Entry = entry;
        MinHeight = ChromeControlStyles.ControlHeight;
        Margin = new Thickness(0, 0, ChromeStyle.SpacingMedium, 0);

        Border selectionBar = new()
        {
            Width = SelectionBarWidth,
            Margin = new Thickness(0, ChromeStyle.SpacingSmall, ChromeStyle.SpacingMedium, ChromeStyle.SpacingSmall),
            CornerRadius = new CornerRadius(SelectionBarWidth / 2),
            Classes = { SelectionBarClass },
        };
        ChromeStyle.SetBrush(selectionBar, Border.BackgroundProperty, ChromeStyle.AccentBrushKey);
        PathIcon icon = ChromeControls.CreateIcon(IconOf(entry.Kind));
        icon.Margin = new Thickness(0, 0, ChromeStyle.SpacingMedium, 0);
        icon.VerticalAlignment = VerticalAlignment.Center;
        ChromeStyle.SetBrush(icon, PathIcon.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
        TextBlock title = new()
        {
            Text = entry.Title,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        Children.Add(selectionBar);
        Children.Add(icon);
        ChromeStyle.SetBrush(error, TextBlock.ForegroundProperty, ChromeStyle.ErrorBrushKey);
        SetDock(error, Dock.Right);
        Children.Add(title);
        if (entry.RelativePath is not null)
        {
            ToolTip.SetTip(this, entry.RelativePath);
        }
    }

    /// <summary>Gets the entry of the row.</summary>
    public FileListEntry Entry { get; }

    /// <summary>Gets or sets whether the row shows the mark of a file that did not load.</summary>
    /// <remarks>The row changes in place. A new row would lose the keyboard focus.</remarks>
    public bool HasError
    {
        get => Children.Contains(error);
        set
        {
            if (value == HasError)
            {
                return;
            }

            if (value)
            {
                // The title is the last child. It fills the space that the other children leave.
                Children.Insert(Children.Count - 1, error);
            }
            else
            {
                _ = Children.Remove(error);
            }
        }
    }

    /// <summary>Gets the icon of a kind of entry.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The icon.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The kind is not a defined value.</exception>
    public static ChromeIcon IconOf(FileKind kind) =>
        kind switch
        {
            FileKind.View => ChromeIcon.View,
            FileKind.Styles => ChromeIcon.Styles,
            FileKind.Resources => ChromeIcon.Resources,
            FileKind.Gallery => ChromeIcon.Gallery,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind is not a defined value."),
        };

    /// <summary>Creates the styles that show the accent bar only for the selected row. Add them to the list.</summary>
    /// <returns>New styles. The second style wins for a selected row, because it comes later.</returns>
    /// <remarks>The styles of the bar set the opacity, not the visibility. Thus the row keeps its layout when the selection changes.</remarks>
    public static Styles CreateSelectionStyles() =>
    [
        new Style(selector => selector.OfType<Border>().Class(SelectionBarClass))
        {
            Setters = { new Setter(OpacityProperty, 0.0) },
        },
        new Style(selector => selector.OfType<ListBoxItem>().Class(":selected").Descendant().OfType<Border>().Class(SelectionBarClass))
        {
            Setters = { new Setter(OpacityProperty, 1.0) },
        },
    ];
}
