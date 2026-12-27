using Avalonia;

namespace AxView.Host.Rendering;

/// <summary>The area in which a visual can show.</summary>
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

    /// <summary>Adds the content that the user can scroll into this area. An area that does not show stays the same.</summary>
    /// <param name="hidden">The length of the hidden content at each side.</param>
    public VisibleArea Scroll(Thickness hidden) =>
        (Left >= Right) || (Top >= Bottom)
            ? this
            : new(Left - hidden.Left, Top - hidden.Top, Right + hidden.Right, Bottom + hidden.Bottom);

    /// <summary>Gives the part of the rectangle that is in this area. The size is zero when no part is in it.</summary>
    public Rect Cut(Rect rect)
    {
        double left = Math.Max(Left, rect.Left);
        double top = Math.Max(Top, rect.Top);
        return new Rect(left, top, Math.Max(0, Math.Min(Right, rect.Right) - left), Math.Max(0, Math.Min(Bottom, rect.Bottom) - top));
    }
}
