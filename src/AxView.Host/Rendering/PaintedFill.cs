using Avalonia;
using Avalonia.Media;

namespace AxView.Host.Rendering;

/// <summary>An area with a background that <see cref="LayoutCheck"/> found in a view.</summary>
/// <param name="Area">The visible area.</param>
/// <param name="Color">The color with its opacity, or null when the fill has no single color, for example an image or a gradient.</param>
/// <param name="Order">The place in the paint order. A larger number is above a smaller number.</param>
internal sealed record PaintedFill(Rect Area, Color? Color, int Order)
{
    /// <summary>Gets a value that tells if the fill hides all that is below it.</summary>
    public bool IsOpaque => Color is { A: byte.MaxValue };
}
