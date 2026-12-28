namespace AxView.Mcp;

/// <summary>The result of one snapshot run for an agent.</summary>
/// <param name="Png">The picture of the view, or null when there is no good picture.</param>
/// <param name="Report">The JSON report of the host, or null when the host did not write one.</param>
/// <param name="Tree">The visual tree as JSON, or null when the run did not ask for it or failed.</param>
/// <param name="Error">The reason of a failed run, or null for a good one.</param>
internal sealed record ViewSnapshot(byte[]? Png, string? Report, string? Tree, string? Error);
