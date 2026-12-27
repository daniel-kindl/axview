using Avalonia;

namespace AxView.Host.Rendering;

/// <summary>The area in which a visual can show. A side that the user can scroll has no limit.</summary>
/// <param name="Left">The left limit.</param>
/// <param name="Top">The top limit.</param>
/// <param name="Right">The right limit.</param>
/// <param name="Bottom">The bottom limit.</param>
internal readonly record struct VisibleArea(double Left, double Top, double Right, double Bottom)
{
    /// <summary>Makes the area of a rectangle.</summary>
    public static VisibleArea Of(Rect rect) => new(rect.Left, rect.Top, rect.Right, rect.Bottom);

    /// <summary>Gives the part of this area that is in the rectangle.</summary>
    public VisibleArea Limit(Rect rect) =>
        new(Math.Max(Left, rect.Left), Math.Max(Top, rect.Top), Math.Min(Right, rect.Right), Math.Min(Bottom, rect.Bottom));

    /// <summary>Removes the limits of each axis that the user can scroll.</summary>
    /// <param name="isHorizontal">True to remove the left and the right limit.</param>
    /// <param name="isVertical">True to remove the top and the bottom limit.</param>
    public VisibleArea Scroll(bool isHorizontal, bool isVertical) =>
        new(
            isHorizontal ? double.NegativeInfinity : Left,
            isVertical ? double.NegativeInfinity : Top,
            isHorizontal ? double.PositiveInfinity : Right,
            isVertical ? double.PositiveInfinity : Bottom);

    /// <summary>Gives the part of the rectangle that is in this area. The size is zero when no part is in it.</summary>
    public Rect Cut(Rect rect)
    {
        double left = Math.Max(Left, rect.Left);
        double top = Math.Max(Top, rect.Top);
        return new Rect(left, top, Math.Max(0, Math.Min(Right, rect.Right) - left), Math.Max(0, Math.Min(Bottom, rect.Bottom) - top));
    }
}
