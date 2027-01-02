using System.Xml;

using AxView.Protocol;

namespace AxView.Resolution;

/// <summary>Selects the first view to show when the user opens a folder. The file list of the preview has the other views.</summary>
internal static class StartView
{
    private static readonly string[] mainViews = ["MainView.axaml", "MainWindow.axaml"];

    // The preview can show these files too, but they are not where a user starts.
    private static readonly HashSet<string> otherRoots = new(StringComparer.Ordinal) { "Application", "ResourceDictionary", "Styles", "Style", "ControlTheme" };

    private static readonly string[] projectPatterns = ["*.csproj", "*.sln", "*.slnx"];

    /// <summary>Selects a view when the folder has a project file or a solution.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="recentFiles">The full paths of the last opened files, newest first.</param>
    /// <returns>The full path of the view, or null when the folder is not a project folder or has no view.</returns>
    public static string? FindInProjectFolder(string folder, IReadOnlyList<string> recentFiles) =>
        projectPatterns.Any(pattern => Directory.EnumerateFiles(folder, pattern).Any()) ? Find(folder, recentFiles) : null;

    /// <summary>Selects a view in the folder and its child folders.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="recentFiles">The full paths of the last opened files, newest first.</param>
    /// <returns>
    /// The full path of the last opened view, else of the main view, else of the first view in the folder that is nearest. Null when there is no view.
    /// </returns>
    public static string? Find(string folder, IReadOnlyList<string> recentFiles)
    {
        // The recent files have no symbolic links in the path of their repository.
        string root = PhysicalFolder.Resolve(Path.GetFullPath(folder));
        List<string> recent = [.. recentFiles];
        return RepositoryFiles.Find(root, "*.axaml")
            .Where(file => ProjectSources.IsAxamlFile(root, file))
            .OrderBy(file => RankOf(recent.FindIndex(other => FilePaths.Comparer.Equals(other, file))))
            .ThenBy(file => RankOf(Array.FindIndex(mainViews, name => name.Equals(Path.GetFileName(file), StringComparison.OrdinalIgnoreCase))))
            .ThenBy(file => file.Count(character => character == Path.DirectorySeparatorChar))
            .ThenBy(file => file, FilePaths.Comparer)
            .FirstOrDefault(IsView);
    }

    // A file that is not in the list comes after each file of the list.
    private static int RankOf(int index) => index < 0 ? int.MaxValue : index;

    private static bool IsView(string file)
    {
        try
        {
            using XmlReader reader = XmlReader.Create(file);
            return reader.MoveToContent() == XmlNodeType.Element && !otherRoots.Contains(reader.LocalName);
        }
        catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException)
        {
            // The user can open a broken file by its name. It is not a good first view.
            return false;
        }
    }
}
