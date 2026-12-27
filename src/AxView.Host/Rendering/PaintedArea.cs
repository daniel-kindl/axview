using Avalonia;

namespace AxView.Host.Rendering;

/// <summary>The place of a text or a fill that <see cref="LayoutCheck"/> found in a view.</summary>
/// <param name="Reach">The part that the user can see, also after a scroll.</param>
/// <param name="Shown">The part that the user sees without a scroll.</param>
/// <param name="Scroller">The nearest scroll area, or null.</param>
internal readonly record struct PaintedArea(Rect Reach, Rect Shown, ScrollArea? Scroller);
