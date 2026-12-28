namespace AxView.Host.UI;

/// <summary>One entry of the file list of the preview window: a file of the project, or the control gallery.</summary>
/// <param name="Title">The text of the row: the file name without extension, or the name of the gallery.</param>
/// <param name="Folder">The folder of the file with <c>/</c> as separator. Empty for the project folder and for the gallery.</param>
/// <param name="RelativePath">The path of the file in the project. Null for the control gallery.</param>
/// <param name="Kind">The kind of the entry.</param>
/// <param name="HasError">True when the last load of the file failed.</param>
internal sealed record FileListEntry(string Title, string Folder, string? RelativePath, FileKind Kind, bool HasError = false)
{
    /// <summary>Gets a value that tells if the entry is the control gallery.</summary>
    public bool IsGallery => RelativePath is null;
}
