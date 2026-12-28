namespace AxView.Host.Rendering;

/// <summary>What <see cref="SnapshotComparison"/> finds when a snapshot does not look like its saved picture.</summary>
/// <param name="SavedFile">The path of the saved picture.</param>
/// <param name="Picture">The path of the picture that marks the changed pixels, or null when there is no picture to compare with.</param>
/// <param name="Message">The difference, in one sentence or two.</param>
internal sealed record SnapshotDifference(string SavedFile, string? Picture, string Message);
