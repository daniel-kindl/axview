namespace AxView.Host.Rendering;

/// <summary>A line of an AXAML file.</summary>
/// <param name="File">The name of the file, or null when Avalonia does not know it.</param>
/// <param name="Line">The line number. The first line is 1.</param>
internal sealed record SourceLine(string? File, int Line);
