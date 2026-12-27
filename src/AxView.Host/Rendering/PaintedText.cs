using Avalonia.Controls;

namespace AxView.Host.Rendering;

/// <summary>A text that <see cref="LayoutCheck"/> found in a view.</summary>
/// <param name="Block">The control of the text.</param>
/// <param name="Text">The text.</param>
/// <param name="Area">The place of the text lines.</param>
/// <param name="Scale">The factor that the transforms of the view give to the font size.</param>
/// <param name="IsSlanted">True when the text is at an angle. Then its area is larger than the text.</param>
/// <param name="Opacity">The opacity of the text with the opacity of its parents.</param>
/// <param name="Order">The place in the paint order. A larger number is above a smaller number.</param>
internal sealed record PaintedText(TextBlock Block, string Text, PaintedArea Area, double Scale, bool IsSlanted, double Opacity, int Order);
