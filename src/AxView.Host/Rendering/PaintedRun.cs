using Avalonia.Media.TextFormatting;

namespace AxView.Host.Rendering;

/// <summary>A part of a text line that has one format.</summary>
/// <param name="Run">The part with its text and its format.</param>
/// <param name="Area">The place of the part.</param>
internal sealed record PaintedRun(TextRun Run, PaintedArea Area);
