using System.Globalization;

namespace AxView.Host.Rendering;

/// <summary>One problem that <see cref="LayoutCheck"/> finds in a view.</summary>
/// <param name="Rule">The rule that the element breaks.</param>
/// <param name="Element">The type and the name of the element, for example <c>TextBlock#lblTitle</c>.</param>
/// <param name="Text">The start of the text of the element, or null for an element without a text.</param>
/// <param name="X">The left edge, relative to the view, in device-independent pixels.</param>
/// <param name="Y">The top edge, relative to the view, in device-independent pixels.</param>
/// <param name="Width">The width of the element, in device-independent pixels.</param>
/// <param name="Height">The height of the element, in device-independent pixels.</param>
/// <param name="Message">The problem, in one sentence or two.</param>
internal sealed record LayoutFinding(
    LayoutRule Rule, string Element, string? Text, double X, double Y, double Width, double Height, string Message)
{
    private const string FieldSeparator = "\t";

    /// <summary>Gives the finding as tab-separated fields on one line: the rule, the element, its place, its text, and the message.</summary>
    public string ToLine()
    {
        string place = string.Create(CultureInfo.InvariantCulture, $"{X},{Y} {Width}x{Height}");
        IEnumerable<string> fields = [Rule.ToString(), Element, place, Text ?? string.Empty, Message];
        return string.Join(FieldSeparator, fields.Select(field => field.ReplaceLineEndings(" ").Replace(FieldSeparator, " ", StringComparison.Ordinal)));
    }
}
