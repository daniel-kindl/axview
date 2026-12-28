namespace AxView.Picker;

/// <summary>A file that the user opened.</summary>
/// <param name="Path">The full path of the AXAML file.</param>
/// <param name="Opened">The day of the last opening, or null when an older AxView version opened it.</param>
internal sealed record RecentFile(string Path, DateOnly? Opened);
