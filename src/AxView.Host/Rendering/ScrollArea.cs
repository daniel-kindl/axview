using Avalonia;

namespace AxView.Host.Rendering;

/// <summary>An area whose content the user can scroll. Null is the area that does not scroll.</summary>
/// <remarks>It is a class and not a record: two areas at the same place are not the same area.</remarks>
internal sealed class ScrollArea(ScrollArea? parent, Rect viewport)
{
    /// <summary>Tells if the content of an area moves when the user scrolls the other area, or if both are the same area.</summary>
    /// <param name="inner">The area to check.</param>
    /// <param name="outer">The other area.</param>
    public static bool IsIn(ScrollArea? inner, ScrollArea? outer)
    {
        ScrollArea? area = inner;
        while (area is not null && !ReferenceEquals(area, outer))
        {
            area = area.Parent;
        }

        return ReferenceEquals(area, outer);
    }

    /// <summary>Gives the place of a rectangle after the user scrolled to it.</summary>
    /// <param name="rect">The rectangle in the inner area.</param>
    /// <param name="inner">The area of the rectangle.</param>
    /// <param name="outer">The area that does not scroll in this step. Null scrolls all the areas.</param>
    /// <returns>The place in the outer area.</returns>
    public static Rect ScrollTo(Rect rect, ScrollArea? inner, ScrollArea? outer)
    {
        for (ScrollArea? area = inner; area is not null && !ReferenceEquals(area, outer); area = area.Parent)
        {
            rect = area.Show(rect);
        }

        return rect;
    }

    private ScrollArea? Parent { get; } = parent;

    private Rect Viewport { get; } = viewport;

    private Rect Show(Rect rect)
    {
        double width = Math.Min(rect.Width, Viewport.Width);
        double height = Math.Min(rect.Height, Viewport.Height);
        return new Rect(
            Math.Clamp(rect.X, Viewport.Left, Math.Max(Viewport.Left, Viewport.Right - width)),
            Math.Clamp(rect.Y, Viewport.Top, Math.Max(Viewport.Top, Viewport.Bottom - height)),
            width,
            height);
    }
}
