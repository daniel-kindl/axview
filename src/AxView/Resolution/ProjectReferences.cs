using System.Xml;
using System.Xml.Linq;

using AxView.Protocol;

namespace AxView.Resolution;

/// <summary>Finds the projects that other projects reference.</summary>
/// <remarks>
/// A project file lists each reference as <c>&lt;ProjectReference Include="../Core/Core.csproj" /&gt;</c>.
/// The path is relative to the folder of the project. It can contain a backslash.
/// Only MSBuild can read a path with a property or a wildcard. For such a path, the references come from the <see cref="RestoreFile"/>.
/// </remarks>
internal static class ProjectReferences
{
    private const string ReferenceElement = "ProjectReference";
    private const string IncludeAttribute = "Include";

    /// <summary>Gives the folders of all projects that the given projects reference, directly or not.</summary>
    /// <param name="projectPaths">The project files to start from. Their folders are not in the result.</param>
    /// <returns>Each folder once, in the order of the search. A reference to a missing file is skipped.</returns>
    public static IReadOnlyList<string> FindDirectories(IEnumerable<string> projectPaths) =>
        [.. FindProjects(projectPaths).Select(project => Path.GetDirectoryName(project)!)];

    /// <summary>Gives all projects that the given projects reference, directly or not.</summary>
    /// <param name="projectPaths">The project files to start from. They are not in the result.</param>
    /// <returns>The full path of each project once, in the order of the search. A reference to a missing file is skipped.</returns>
    public static IReadOnlyList<string> FindProjects(IEnumerable<string> projectPaths)
    {
        HashSet<string> visited = new(projectPaths.Select(Path.GetFullPath), FilePaths.Comparer);
        Queue<string> pending = new(visited);
        List<string> projects = [];
        while (pending.Count > 0)
        {
            foreach (string reference in ReadReferences(pending.Dequeue()))
            {
                if (visited.Add(reference))
                {
                    pending.Enqueue(reference);
                    projects.Add(reference);
                }
            }
        }

        return projects;
    }

    private static IEnumerable<string> ReadReferences(string projectPath)
    {
        XDocument document;
        try
        {
            document = XDocument.Load(projectPath);
        }
        catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException)
        {
            // A broken or missing project file has no references for us. The build reports the problem.
            return [];
        }

        string directory = Path.GetDirectoryName(projectPath)!;
        string[] references = [.. document.Descendants()
            .Where(e => e.Name.LocalName == ReferenceElement)
            .Select(e => e.Attribute(IncludeAttribute)?.Value)
            .OfType<string>()
            .Select(include => Path.GetFullPath(Path.Combine(directory, include.Replace('\\', '/'))))];
        string[] found = [.. references.Where(File.Exists)];
        return found.Length == references.Length ? found : found.Concat(RestoreFile.Read(projectPath)?.References.Where(File.Exists) ?? []);
    }
}
