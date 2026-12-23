using System.IO.Enumeration;

namespace AxView.Resolution;

/// <summary>Finds files in the repository of a project.</summary>
internal static class RepositoryFiles
{
    private static readonly bool isCaseIgnored = !OperatingSystem.IsLinux();

    /// <summary>Compares two paths with the rule of the operating system for upper and lower case.</summary>
    public static StringComparer PathComparer { get; } = isCaseIgnored ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    // These folders can contain many thousands of files, and never an app output or a project.
    private static readonly HashSet<string> skippedFolders = new(StringComparer.OrdinalIgnoreCase) { ".git", "node_modules", "obj" };

    private static readonly EnumerationOptions options = new() { RecurseSubdirectories = true, IgnoreInaccessible = true };

    /// <summary>Gives the nearest folder above the project with a <c>.git</c> folder or a solution. Without one, gives the parent folder.</summary>
    /// <param name="projectPath">The project file.</param>
    public static string FindRoot(string projectPath)
    {
        string projectDirectory = Path.GetDirectoryName(Path.GetFullPath(projectPath))!;
        for (DirectoryInfo? directory = new(projectDirectory); directory is not null; directory = directory.Parent)
        {
            bool isRoot = Directory.Exists(Path.Combine(directory.FullName, ".git"))
                || Directory.EnumerateFiles(directory.FullName, "*.sln").Any()
                || Directory.EnumerateFiles(directory.FullName, "*.slnx").Any();
            if (isRoot)
            {
                return directory.FullName;
            }
        }

        return Directory.GetParent(projectDirectory)?.FullName ?? projectDirectory;
    }

    /// <summary>Gives the files of the folder and its child folders whose name agrees with the pattern.</summary>
    /// <param name="root">The folder to search.</param>
    /// <param name="pattern">A file name, or a pattern such as <c>*.csproj</c>.</param>
    public static IEnumerable<string> Find(string root, string pattern) =>
        new FileSystemEnumerable<string>(root, (ref entry) => entry.ToFullPath(), options)
        {
            ShouldIncludePredicate = (ref entry) =>
                !entry.IsDirectory && FileSystemName.MatchesSimpleExpression(pattern, entry.FileName, isCaseIgnored),
            ShouldRecursePredicate = (ref entry) => !skippedFolders.Contains(entry.FileName.ToString()),
        };
}
