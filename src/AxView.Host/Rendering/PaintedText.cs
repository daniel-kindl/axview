using Avalonia;
using Avalonia.Controls;

namespace AxView.Host.Rendering;

/// <summary>A text that <see cref="LayoutCheck"/> found in a view.</summary>
/// <param name="Block">The control of the text.</param>
/// <param name="Text">The text.</param>
/// <param name="Area">The visible area of the text lines.</param>
/// <param name="Opacity">The opacity of the text with the opacity of its parents.</param>
/// <param name="Order">The place in the paint order. A larger number is above a smaller number.</param>
internal sealed record PaintedText(TextBlock Block, string Text, Rect Area, double Opacity, int Order);
