using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace AxView.Host.Rendering;

/// <summary>Finds the element at a point of a laid-out view, and describes it.</summary>
/// <remarks>
/// An element is a control that the user wrote in a file. A part of a control template is not one: a click on the border of a button finds
/// the button.
/// </remarks>
internal static class ElementInspector
{
    private const string None = "None";

    // The label for the user, and the name of the Avalonia property. Many control types have a property of their own with the same name.
    private static readonly (string Label, string Property)[] properties =
    [
        ("Margin", "Margin"),
        ("Padding", "Padding"),
        ("Background", "Background"),
        ("Foreground", "Foreground"),
        ("Font size", "FontSize"),
        ("Radius", "CornerRadius"),
    ];

    /// <summary>Finds the element at a point.</summary>
    /// <param name="root">The view.</param>
    /// <param name="point">The point, relative to the view.</param>
    /// <returns>The front element that draws something there, else the front element without a drawing, else null.</returns>
    public static Control? Find(Control root, Point point)
    {
        // A transparent panel can cover the full view. The user looks at the elements below it.
        Visual? hit = FindVisual(root, root, point, IsPainted) ?? FindVisual(root, root, point, _ => true);
        return hit is null ? null : ElementOf(root, hit);
    }

    /// <summary>Describes the size and the look of an element. A value that the element does not have is not in the list.</summary>
    /// <param name="element">The element.</param>
    public static IReadOnlyList<ElementDetail> Describe(Control element)
    {
        List<ElementDetail> details = [new("Size", $"{Text(element.Bounds.Width)} × {Text(element.Bounds.Height)}")];
        foreach ((string label, string name) in properties)
        {
            if (AvaloniaPropertyRegistry.Instance.FindRegistered(element, name) is AvaloniaProperty property)
            {
                details.Add(new ElementDetail(label, Text(element.GetValue(property))));
            }
        }

        return details;
    }

    // The last child is in front. A child can be outside its parent when the parent does not clip.
    private static Visual? FindVisual(Visual root, Visual visual, Point point, Func<Visual, bool> isWanted)
    {
        if (!visual.IsVisible || visual.Opacity == 0 || root.TransformToVisual(visual) is not Matrix matrix)
        {
            return null;
        }

        Point local = point.Transform(matrix);
        bool isInside = new Rect(visual.Bounds.Size).Contains(local);
        if ((!isInside && visual.ClipToBounds) || visual.Clip?.FillContains(local) == false)
        {
            return null;
        }

        // OrderBy keeps the order of the children that have the same index.
        foreach (Visual child in visual.GetVisualChildren().OrderBy(child => child.ZIndex).Reverse())
        {
            if (FindVisual(root, child, point, isWanted) is Visual found)
            {
                return found;
            }
        }

        return isInside && isWanted(visual) ? visual : null;
    }

    private static bool IsPainted(Visual visual) =>
        visual switch
        {
            Panel panel => IsPainted(panel.Background),
            Border border => IsPainted(border.Background) || (IsPainted(border.BorderBrush) && border.BorderThickness != default),
            ContentPresenter presenter => IsPainted(presenter.Background),
            Decorator => false,
            _ => visual.GetVisualChildren().FirstOrDefault() is null,
        };

    private static bool IsPainted(IBrush? brush) =>
        brush is not null && brush.Opacity > 0 && brush is not ISolidColorBrush { Color.A: 0 };

    private static Control? ElementOf(Control root, Visual hit)
    {
        Visual? current = hit;
        while (current is not null && current != root)
        {
            // The presenter of a button makes a text block for a text. The user wrote the button.
            if (current.TemplatedParent is null && current is Control control && !IsMadeText(control))
            {
                return control;
            }

            current = current.TemplatedParent as Visual ?? current.GetVisualParent();
        }

        return current as Control;
    }

    private static bool IsMadeText(Control control) =>
        control is TextBlock && control.GetVisualParent() is ContentPresenter { Content: string, TemplatedParent: not null };

    private static string Text(object? value) =>
        value switch
        {
            null => None,
            double number => Text(number),
            Thickness side when side.IsUniform => Text(side.Left),
            Thickness side when side.Left == side.Right && side.Top == side.Bottom => $"{Text(side.Left)}, {Text(side.Top)}",
            Thickness side => $"{Text(side.Left)}, {Text(side.Top)}, {Text(side.Right)}, {Text(side.Bottom)}",
            CornerRadius corner when corner.IsUniform => Text(corner.TopLeft),
            CornerRadius corner => $"{Text(corner.TopLeft)}, {Text(corner.TopRight)}, {Text(corner.BottomRight)}, {Text(corner.BottomLeft)}",
            ISolidColorBrush brush => Text(brush.Color),
            _ => value.GetType().Name,
        };

    private static string Text(double number) => number.ToString("0.##", CultureInfo.InvariantCulture);

    // XAML writes the alpha first. An opaque color does not need it.
    private static string Text(Color color) =>
        color.A == byte.MaxValue ? $"#{color.R:X2}{color.G:X2}{color.B:X2}" : $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
}
