using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

using AxView.Chrome;
using AxView.Host.Rendering;

namespace AxView.Host.UI;

/// <summary>Shows the type, the line and the values of the selected element.</summary>
internal sealed class InspectPanel : Border
{
    /// <summary>The name of the square that shows the color of a value.</summary>
    public const string SwatchName = "swatch";

    private const double PanelWidth = 240;
    private const double HeaderHeight = 40;
    private const double SwatchSize = 16;

    private readonly TextBlock title = new()
    {
        FontWeight = FontWeight.SemiBold,
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis,
    };

    private readonly SelectableTextBlock line = new() { TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel groups = new() { Spacing = ChromeStyle.SpacingExtraLarge };
    private IReadOnlyList<ElementDetail> shownDetails = [];

    /// <summary>Creates a hidden panel.</summary>
    /// <param name="close">Called when the user closes the panel.</param>
    public InspectPanel(Action close)
    {
        IsVisible = false;
        Width = PanelWidth;
        BorderThickness = new Thickness(1, 0, 0, 0);
        ChromeControlStyles.Apply(this);
        ChromeStyle.SetBrush(this, BackgroundProperty, ChromeStyle.WindowBrushKey);
        ChromeStyle.SetBrush(this, BorderBrushProperty, ChromeStyle.BorderBrushKey);
        ChromeStyle.SetBrush(line, TextBlock.ForegroundProperty, ChromeStyle.AccentBrushKey);

        Button closeButton = ChromeControls.CreateIconButton(ChromeIcon.Close, "Close");
        closeButton.Click += (_, _) => close();
        DockPanel.SetDock(closeButton, Dock.Right);
        DockPanel header = new()
        {
            Height = HeaderHeight,
            Margin = new Thickness(ChromeStyle.SpacingLarge, 0, ChromeStyle.SpacingSmall, 0),
            Children = { closeButton, title },
        };
        DockPanel.SetDock(header, Dock.Top);
        Child = new DockPanel
        {
            Children =
            {
                header,
                new ScrollViewer
                {
                    Content = new StackPanel
                    {
                        Margin = new Thickness(ChromeStyle.SpacingLarge, 0, ChromeStyle.SpacingLarge, ChromeStyle.SpacingLarge),
                        Spacing = ChromeStyle.SpacingLarge,
                        Children = { line, groups },
                    },
                },
            },
        };
    }

    /// <summary>Shows an element, or hides the panel.</summary>
    /// <param name="element">The element. Null hides the panel.</param>
    /// <param name="shownFile">The name of the file in the preview. The panel names only another file.</param>
    public void Show(Control? element, string? shownFile)
    {
        IsVisible = element is not null;
        if (element is null)
        {
            return;
        }

        title.Text = string.IsNullOrEmpty(element.Name) ? element.GetType().Name : $"{element.GetType().Name} #{element.Name}";
        SourceLine? source = SourceLines.Find(element);
        line.IsVisible = source is not null;
        line.Text = source is null
            ? null
            : source.File is null || source.File == shownFile ? $"Line {source.Line}" : $"{source.File}, line {source.Line}";
        ShowDetails(new ElementDescription(element).Collect());
    }

    // The window calls this after each layout. New rows for the same values would start a layout again.
    private void ShowDetails(IReadOnlyList<ElementDetail> details)
    {
        if (details.SequenceEqual(shownDetails))
        {
            return;
        }

        shownDetails = details;
        groups.Children.Clear();
        groups.Children.AddRange(details.GroupBy(detail => detail.Group, CreateGroup));
    }

    private static StackPanel CreateGroup(string name, IEnumerable<ElementDetail> details)
    {
        TextBlock groupTitle = new() { Text = name, FontSize = ChromeStyle.FontSizeNormal, FontWeight = FontWeight.SemiBold };
        ChromeStyle.SetBrush(groupTitle, TextBlock.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
        StackPanel group = new() { Spacing = ChromeStyle.SpacingMedium, Children = { groupTitle } };
        group.Children.AddRange(details.Select(CreateRow));
        return group;
    }

    private static DockPanel CreateRow(ElementDetail detail)
    {
        TextBlock name = new() { Text = detail.Name, Margin = new Thickness(0, 0, ChromeStyle.SpacingLarge, 0) };
        ChromeStyle.SetBrush(name, TextBlock.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
        SelectableTextBlock value = new() { Text = detail.Value, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Right };
        DockPanel.SetDock(name, Dock.Left);
        DockPanel.SetDock(value, Dock.Right);
        DockPanel row = new() { LastChildFill = false, Children = { name, value } };

        // The square is at the left of the value. Thus the values of all rows end at the same place.
        if (detail.Brush is IBrush brush)
        {
            Border swatch = CreateSwatch(brush);
            DockPanel.SetDock(swatch, Dock.Right);
            row.Children.Add(swatch);
        }

        return row;
    }

    // The squares below the brush show how transparent it is.
    private static Border CreateSwatch(IBrush brush)
    {
        UniformGrid squares = new() { Rows = 2, Columns = 2 };
        foreach (IBrush color in new[] { Brushes.White, Brushes.Silver, Brushes.Silver, Brushes.White })
        {
            squares.Children.Add(new Border { Background = color });
        }

        Border swatch = new()
        {
            Name = SwatchName,
            Width = SwatchSize,
            Height = SwatchSize,
            Margin = new Thickness(0, 0, ChromeStyle.SpacingMedium, 0),
            VerticalAlignment = VerticalAlignment.Center,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(ChromeStyle.CornerRadius - 1),
            ClipToBounds = true,
            Child = new Panel { Children = { squares, new Border { Background = brush } } },
        };
        ChromeStyle.SetBrush(swatch, BorderBrushProperty, ChromeStyle.MutedTextBrushKey);
        return swatch;
    }
}
