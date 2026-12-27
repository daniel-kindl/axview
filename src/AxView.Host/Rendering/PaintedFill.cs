using Avalonia;
using Avalonia.Media;

namespace AxView.Host.Rendering;

/// <summary>An area with a background that <see cref="LayoutCheck"/> found in a view.</summary>
/// <param name="Area">The place of the fill.</param>
/// <param name="Color">The color with its opacity, or null when the fill has no single color, for example an image or a gradient.</param>
/// <param name="Order">The place in the paint order. A larger number is above a smaller number.</param>
internal sealed record PaintedFill(PaintedArea Area, Color? Color, int Order)
{
    /// <summary>Gets a value that tells if the fill hides, or possibly hides, all that is below it.</summary>
    public bool CanHide => Color is null or { A: byte.MaxValue };

    /// <summary>Gives the area of the fill and the place of a rectangle, for a user who scrolled to the rectangle.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <param name="scroller">The scroll area of the rectangle.</param>
    public (Rect Fill, Rect Rect) Compare(Rect rect, ScrollArea? scroller) =>
        ScrollArea.IsIn(scroller, Area.Scroller)
            ? (Area.Reach, ScrollArea.ScrollTo(rect, scroller, Area.Scroller))
            : (Area.Shown, ScrollArea.ScrollTo(rect, scroller, outer: null));
}
