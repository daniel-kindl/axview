using Avalonia.Media;

namespace AxView.Host.Rendering;

/// <summary>One value of an element, as text for the user.</summary>
/// <param name="Group">The title of the group of values, for example <c>Layout</c>.</param>
/// <param name="Name">The name of the value, for example <c>Margin</c>.</param>
/// <param name="Value">The value, for example <c>8, 4</c>.</param>
/// <param name="Brush">The brush of a color value, or null for the other values.</param>
internal sealed record ElementDetail(string Group, string Name, string Value, IBrush? Brush = null);
