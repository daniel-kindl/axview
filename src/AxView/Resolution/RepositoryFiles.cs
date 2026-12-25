using System.IO.Enumeration;

using AxView.Protocol;

namespace AxView.Resolution;

/// <summary>Finds files in the repository of a project.</summary>
internal static class RepositoryFiles
{
    private static readonly bool isCaseIgnored = FilePaths.Comparison == StringComparison.OrdinalIgnoreCase;

    // These folders can contain many thousands of files, and never an app output or a project.
    private static readonly HashSet<string> skippedFolders = new(StringComparer.OrdinalIgnoreCase) { ".git", "node_modules", "obj" };

    private static readonly EnumerationOptions options = new() { RecurseSubdirectories = true, IgnoreInaccessible = true };

    private static readonly EnumerationOptions oneFolder = new() { IgnoreInaccessible = true };

    /// <summary>Gives the nearest folder above the project with a <c>.git</c> folder or a solution. Without one, gives the parent folder.</summary>
    /// <param name="projectPath">The project file.</param>
    public static string FindRoot(string projectPath) => FindRootAbove(Path.GetDirectoryName(Path.GetFullPath(projectPath))!);

    /// <summary>Replaces the symbolic links in the path of the repository. See <see cref="PhysicalFolder"/>.</summary>
    /// <remarks>
    /// A link inside the repository stays, for example a project folder or a <c>bin</c> folder on another disk.
    /// The other projects use the path with that link, and its target can be in no repository.
    /// In two cases the folders do not tell which path the builds use: a linked project folder with its own repository inside another
    /// repository, and a link to a project in no repository. The path of the last restore then wins, because the <c>obj</c> folder has it.
    /// </remarks>
    /// <param name="path">The full path of a file or a folder. A path in no project stays the same.</param>
    public static string ReplaceLinksAbove(string path)
    {
        string? projectDirectory = Path.GetDirectoryName(path);
        while (projectDirectory is not null && !HasFile(projectDirectory, "*.csproj"))
        {
            projectDirectory = Path.GetDirectoryName(projectDirectory);
        }

        if (projectDirectory is null)
        {
            return path;
        }

        if (HasUnclearPath(projectDirectory) && FindRestoredDirectory(projectDirectory) is string restoredDirectory)
        {
            return Path.Combine(restoredDirectory, Path.GetRelativePath(projectDirectory, path));
        }

        // A link outside each repository can go to a project in a repository.
        bool isLinkIntoRepository = FindMarkedRoot(projectDirectory) is null
            && FindMarkedRoot(PhysicalFolder.Resolve(projectDirectory)) is not null;
        string root = isLinkIntoRepository ? projectDirectory : FindRootAbove(projectDirectory);
        return Path.Combine(PhysicalFolder.Resolve(root), Path.GetRelativePath(root, path));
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

    private static bool HasUnclearPath(string projectDirectory)
    {
        if (FindMarkedRoot(projectDirectory) is not string root)
        {
            return FindMarkedRoot(PhysicalFolder.Resolve(projectDirectory)) is null;
        }

        return Path.GetDirectoryName(root) is string parent
            && FindMarkedRoot(parent) is not null
            && Path.Combine(PhysicalFolder.Resolve(parent), Path.GetFileName(root)) != PhysicalFolder.Resolve(root);
    }

    private static string? FindRestoredDirectory(string projectDirectory) =>
        Directory.EnumerateFiles(projectDirectory, "*.csproj", oneFolder)
            .Select(project => RestoreFile.Read(project)?.ProjectDirectory)
            .FirstOrDefault(directory => directory is not null);

    private static string FindRootAbove(string projectDirectory) =>
        FindMarkedRoot(projectDirectory) ?? Path.GetDirectoryName(projectDirectory) ?? projectDirectory;

    private static string? FindMarkedRoot(string directory)
    {
        for (string? folder = directory; folder is not null; folder = Path.GetDirectoryName(folder))
        {
            if (Directory.Exists(Path.Combine(folder, ".git")) || HasFile(folder, "*.sln") || HasFile(folder, "*.slnx"))
            {
                return folder;
            }
        }

        return null;
    }

    private static bool HasFile(string folder, string pattern) =>
        Directory.Exists(folder) && Directory.EnumerateFiles(folder, pattern, oneFolder).Any();
}
