namespace AxView.Host.Rendering;

/// <summary>The values that a visual in <see cref="LayoutCheck"/> gets from its parents.</summary>
/// <param name="Reach">The area in which the visual can show, also after a scroll.</param>
/// <param name="Shown">The area in which the visual shows without a scroll.</param>
/// <param name="Scroller">The nearest scroll area, or null.</param>
/// <param name="Opacity">The opacity of all the parents.</param>
/// <param name="IsInView">True when the visual is in the view to check.</param>
internal readonly record struct VisitState(VisibleArea Reach, VisibleArea Shown, ScrollArea? Scroller, double Opacity, bool IsInView);
