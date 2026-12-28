using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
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

    // A thinner line is hard to click.
    private const double MinStroke = 6;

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
        Visual? hit = FindVisual(root, root, point, IsPainted) ?? FindVisual(root, root, point, (_, _) => true);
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
                object? value = element.GetValue(property);
                details.Add(new ElementDetail(label, Text(value), value as IBrush));
            }
        }

        return details;
    }

    /// <summary>Writes a value as XAML writes it. A value without a text gives the name of its type.</summary>
    /// <param name="value">The value of a property.</param>
    public static string Text(object? value) =>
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

    // The last child is in front. A child can be outside its parent when the parent does not clip.
    private static Visual? FindVisual(Visual root, Visual visual, Point point, Func<Visual, Point, bool> isWanted)
    {
        if (!visual.IsVisible || visual.Opacity == 0 || root.TransformToVisual(visual) is not Matrix matrix)
        {
            return null;
        }

        Point local = point.Transform(matrix);
        bool isInside = new Rect(visual.Bounds.Size).Contains(local);
        if ((visual.ClipToBounds && !(isInside && IsInCorners(visual, local))) || visual.Clip?.FillContains(local) == false)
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

        return isInside && isWanted(visual, local) ? visual : null;
    }

    private static bool IsPainted(Visual visual, Point point) =>
        visual switch
        {
            Panel panel => IsPainted(panel.Background),
            Border or ContentPresenter when !IsInCorners(visual, point) => false,
            Border border => IsPainted(border.Background)
                || (IsPainted(border.BorderBrush) && IsOnBorder(border, border.BorderThickness, border.CornerRadius, point)),
            ContentPresenter presenter => IsPainted(presenter.Background)
                || (IsPainted(presenter.BorderBrush) && IsOnBorder(presenter, presenter.BorderThickness, presenter.CornerRadius, point)),
            Shape shape => IsPainted(shape, point),
            Decorator => false,
            _ => visual.GetVisualChildren().FirstOrDefault() is null,
        };

    // The middle of a border without a background shows the elements below it. But the middle of a button with only a border is the button.
    private static bool IsOnBorder(Visual visual, Thickness border, CornerRadius corners, Point point)
    {
        if (border == default || visual.TemplatedParent is not null)
        {
            return border != default;
        }

        // A thick border makes the inner corners less round.
        CornerRadius inner = new(
            Math.Max(0, corners.TopLeft - Math.Max(border.Left, border.Top)),
            Math.Max(0, corners.TopRight - Math.Max(border.Right, border.Top)),
            Math.Max(0, corners.BottomRight - Math.Max(border.Right, border.Bottom)),
            Math.Max(0, corners.BottomLeft - Math.Max(border.Left, border.Bottom)));
        return !IsInRoundRect(new Rect(visual.Bounds.Size).Deflate(border), inner, point);
    }

    private static bool IsInCorners(Visual visual, Point point) =>
        visual switch
        {
            Border border => IsInRoundRect(new Rect(border.Bounds.Size), border.CornerRadius, point),
            ContentPresenter presenter => IsInRoundRect(new Rect(presenter.Bounds.Size), presenter.CornerRadius, point),
            _ => true,
        };

    private static bool IsInRoundRect(Rect rect, CornerRadius corners, Point point)
    {
        // Avalonia also makes a radius smaller when it is larger than the half of a side.
        double limit = Math.Min(rect.Width, rect.Height) / 2;
        bool isLeft = point.X < rect.Center.X;
        bool isTop = point.Y < rect.Center.Y;
        double corner = (isLeft, isTop) switch
        {
            (true, true) => corners.TopLeft,
            (false, true) => corners.TopRight,
            (false, false) => corners.BottomRight,
            (true, false) => corners.BottomLeft,
        };
        double radius = Math.Min(corner, limit);

        // The distances from the point to the middle of the circle of the corner. Zero or less is beside the corner.
        double x = radius - (isLeft ? point.X - rect.Left : rect.Right - point.X);
        double y = radius - (isTop ? point.Y - rect.Top : rect.Bottom - point.Y);
        return rect.Contains(point) && (x <= 0 || y <= 0 || (x * x) + (y * y) <= radius * radius);
    }

    private static bool IsPainted(Shape shape, Point point) =>
        shape.RenderedGeometry is Geometry geometry
        && ((IsPainted(shape.Fill) && geometry.FillContains(point))
            || (IsPainted(shape.Stroke) && shape.StrokeThickness > 0
                && geometry.StrokeContains(new Pen(shape.Stroke, Math.Max(shape.StrokeThickness, MinStroke)), point)));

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

    private static string Text(double number) => number.ToString("0.##", CultureInfo.InvariantCulture);

    // XAML writes the alpha first. An opaque color does not need it.
    private static string Text(Color color) =>
        color.A == byte.MaxValue ? $"#{color.R:X2}{color.G:X2}{color.B:X2}" : $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
}
