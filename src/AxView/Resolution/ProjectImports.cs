using System.Xml;
using System.Xml.Linq;

using AxView.Protocol;

namespace AxView.Resolution;

/// <summary>Finds the files that a project file imports.</summary>
/// <remarks>
/// A file lists each import as <c>&lt;Import Project="../build/Avalonia.props" /&gt;</c>. The path is relative to the folder of that file.
/// It can start with <c>$(MSBuildThisFileDirectory)</c>, and its file name can have wildcards.
/// An import with another property is skipped, because only MSBuild knows its value. See <see cref="HasUnknown"/>.
/// A file in an <c>obj</c> folder is skipped too. A build can write it each time.
/// </remarks>
internal static class ProjectImports
{
    private const string ThisDirectoryProperty = "$(MSBuildThisFileDirectory)";
    private const string BuildFolder = "obj";

    /// <summary>Gives the files and all files that they import, directly or not.</summary>
    /// <param name="files">The files to start from.</param>
    /// <returns>The full path of each file once.</returns>
    public static IReadOnlyCollection<string> FindAll(IEnumerable<string> files)
    {
        HashSet<string> found = new(files.Select(Path.GetFullPath), FilePaths.Comparer);
        Queue<string> pending = new(found);
        while (pending.TryDequeue(out string? file))
        {
            foreach (string import in ReadImports(file).Where(found.Add))
            {
                pending.Enqueue(import);
            }
        }

        return found;
    }

    /// <summary>Tells if the files, or the files that they import, have an import whose path only MSBuild knows.</summary>
    /// <param name="files">The files to start from.</param>
    public static bool HasUnknown(IEnumerable<string> files) =>
        FindAll(files).SelectMany(ReadPaths).Any(path => path.Contains("$(", StringComparison.Ordinal));

    /// <summary>Tells if a build can write the file. Such a file is in an <c>obj</c> folder.</summary>
    /// <param name="directory">The folder of the file that imports it. The repository itself can be below a folder with that name.</param>
    /// <param name="path">The full path of the imported file.</param>
    public static bool IsBuildFile(string directory, string path) =>
        Path.GetRelativePath(directory, path).Split(Path.DirectorySeparatorChar).Contains(BuildFolder, StringComparer.OrdinalIgnoreCase);

    private static IEnumerable<string> ReadImports(string file)
    {
        string directory = Path.GetDirectoryName(file)!;
        return ReadPaths(file)
            .Select(path => Path.GetFullPath(Path.Combine(directory, path)))
            .Where(path => !IsBuildFile(directory, path))
            .SelectMany(Expand);
    }

    // Gives the paths as they are in the file, relative to its folder.
    private static IEnumerable<string> ReadPaths(string file)
    {
        XDocument document;
        try
        {
            document = XDocument.Load(file);
        }
        catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException)
        {
            // A broken file, or a global.json, imports nothing.
            return [];
        }

        return document.Descendants()
            .Where(e => e.Name.LocalName == "Import")
            .Select(e => e.Attribute("Project")?.Value)
            .OfType<string>()
            .Select(path => path.Replace(ThisDirectoryProperty, "./", StringComparison.OrdinalIgnoreCase).Replace('\\', '/'));
    }

    // Gives no file when the path does not exist.
    private static string[] Expand(string path)
    {
        string? directory = Path.GetDirectoryName(path);
        return Directory.Exists(directory) ? Directory.GetFiles(directory, Path.GetFileName(path)) : [];
    }
}
