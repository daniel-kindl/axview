namespace AxView.Protocol;

/// <summary>The snapshot options that the user gives on the launcher command line.</summary>
/// <remarks><see cref="HostOptions.ValidateMode"/> checks that the options select one host mode.</remarks>
/// <param name="Path">If set, the host saves one PNG to this path and exits.</param>
/// <param name="AllDirectory">If set, the host saves one PNG for each AXAML file of the project in this folder and exits.</param>
/// <param name="ViewModelName">If set, the full name of the ViewModel type for the DataContext of a snapshot.</param>
/// <param name="Size">If set, the size of each snapshot.</param>
/// <param name="Theme">If set, the theme variant of each snapshot.</param>
/// <param name="TreePath">If set, the host saves the visual tree of the snapshot to this JSON file.</param>
/// <param name="ReportPath">If set, the host saves the result, the load time, the error, and the log of the snapshot to this JSON file.</param>
/// <param name="FitsContent">If true, each PNG has the size of the view content, not the size of the snapshot.</param>
/// <param name="ChecksLayout">If true, the host also looks for layout problems in each view.</param>
/// <param name="Variants">If set, the list of the <see cref="SnapshotVariant"/> values to save. The size, the theme, and the culture are then null.</param>
/// <param name="Culture">If set, the name of the culture of the app in each snapshot.</param>
/// <param name="ComparePath">If set, the saved PNG for <paramref name="Path"/>, or the folder of the saved PNGs for <paramref name="AllDirectory"/>.</param>
/// <param name="State">If set, the element of the snapshot that gets a state. Only for <paramref name="Path"/>.</param>
internal sealed record SnapshotRequest(
    string? Path = null,
    string? AllDirectory = null,
    string? ViewModelName = null,
    PreviewSize? Size = null,
    PreviewTheme? Theme = null,
    string? TreePath = null,
    string? ReportPath = null,
    bool FitsContent = false,
    bool ChecksLayout = false,
    string? Variants = null,
    string? Culture = null,
    string? ComparePath = null,
    StateRequest? State = null)
{
    /// <summary>No snapshot. The host shows the interactive preview window.</summary>
    public static SnapshotRequest None { get; } = new();

    /// <summary>Gets a value that tells if the request selects a snapshot mode.</summary>
    public bool IsSnapshot => Path is not null || AllDirectory is not null;
}
