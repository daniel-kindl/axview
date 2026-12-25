using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;

using AxView.Protocol;

namespace AxView.Resolution;

/// <summary>The facts of the last restore of a project.</summary>
/// <remarks>
/// Each restore writes the file <c>obj/Ui.csproj.nuget.dgspec.json</c>. It also has the referenced projects:
/// <code>{ "projects": { "/src/Ui/Ui.csproj": { "restore": { "projectPath": "/src/Ui/Ui.csproj",
/// "frameworks": { "net10.0": { "projectReferences": { "/src/Core/Core.csproj": { } } } } } } } }</code>
/// The paths are the paths that the restore used. A symbolic link gives a project more than one path.
/// A project with its <c>obj</c> folder in another place, for example with the artifacts output, has no such file for AxView.
/// </remarks>
/// <param name="ProjectDirectory">The folder of the project, with the path that the restore used.</param>
/// <param name="References">The full paths of the projects that the project references, relative to the folder that the caller used.</param>
internal sealed record RestoreFile(string ProjectDirectory, IReadOnlyList<string> References)
{
    // The search for the apps of a library reads the same files for each project of the repository.
    private static readonly ConcurrentDictionary<(string ProjectPath, DateTime WriteTime), RestoreFile?> cache = new();

    /// <summary>Reads the file of a project.</summary>
    /// <param name="projectPath">The full path of the project file.</param>
    /// <returns>Null when there is no file, when it is damaged, or when it is about another project.</returns>
    public static RestoreFile? Read(string projectPath)
    {
        string directory = Path.GetDirectoryName(projectPath)!;
        string file = Path.Combine(directory, "obj", Path.GetFileName(projectPath) + ".nuget.dgspec.json");
        return File.Exists(file) ? cache.GetOrAdd((projectPath, File.GetLastWriteTimeUtc(file)), _ => Parse(projectPath, directory, file)) : null;
    }

    private static RestoreFile? Parse(string projectPath, string directory, string file)
    {
        try
        {
            JsonNode? restore = JsonNode.Parse(File.ReadAllText(file))?["projects"]?.AsObject()
                .Select(project => project.Value?["restore"])
                .FirstOrDefault(node => IsSameProject(node?["projectPath"]?.GetValue<string>(), projectPath));
            string? restoredDirectory = Path.GetDirectoryName(restore?["projectPath"]?.GetValue<string>());
            if (restoredDirectory is null)
            {
                return null;
            }

            IEnumerable<string> references = (restore?["frameworks"] as JsonObject ?? [])
                .SelectMany(framework => framework.Value?["projectReferences"] as JsonObject ?? [])
                .Select(reference => Path.GetFullPath(Path.Combine(directory, Path.GetRelativePath(restoredDirectory, reference.Key))));
            return new RestoreFile(restoredDirectory, [.. references]);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            // The next restore writes a damaged file again.
            return null;
        }
    }

    // A project can have moved after the restore. Then the path of the restore is another folder.
    private static bool IsSameProject(string? restoredPath, string projectPath) =>
        restoredPath is not null
            && Path.GetFileName(restoredPath) == Path.GetFileName(projectPath)
            && FilePaths.Comparer.Equals(
                PhysicalFolder.Resolve(Path.GetDirectoryName(restoredPath)!), PhysicalFolder.Resolve(Path.GetDirectoryName(projectPath)!));
}
