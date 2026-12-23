using System.Xml;
using System.Xml.Linq;

using AxView.Protocol;
using AxView.Resolution;

namespace AxView.Building;

/// <summary>Finds the desktop apps of a repository in its project files.</summary>
/// <remarks>
/// A desktop app has the output type <c>Exe</c> or <c>WinExe</c> and references the Avalonia.Desktop package.
/// Each of the two can be in the project file or in a shared file such as <c>Directory.Build.props</c>.
/// The package can also come from a referenced project.
/// </remarks>
internal static class DesktopApps
{
    private const string DesktopPackage = "Avalonia.Desktop";

    private static readonly string[] appOutputTypes = ["Exe", "WinExe"];

    /// <summary>Tells if the repository has a desktop app for the project. The user must build that app, because it has the real styles.</summary>
    /// <param name="viewProject">The project of the view.</param>
    /// <returns>True when the project is a desktop app, or when a desktop app references it.</returns>
    public static bool HasAppFor(string viewProject)
    {
        string fullProject = Path.GetFullPath(viewProject);
        return RepositoryFiles.Find(RepositoryFiles.FindRoot(fullProject), "*.csproj").Any(project => IsAppFor(project, fullProject));
    }

    private static bool IsAppFor(string project, string viewProject)
    {
        IReadOnlyList<string> references = ProjectReferences.FindProjects([project]);
        return (FilePaths.Comparer.Equals(project, viewProject) || references.Contains(viewProject, FilePaths.Comparer))
            && FilesOf(project).Any(HasAppOutputType)
            && references.Prepend(project).SelectMany(FilesOf).Any(ReferencesDesktopPackage);
    }

    private static IEnumerable<string> FilesOf(string project) =>
        SharedProjectFiles.FindAbove(project).Where(file => Path.GetFileName(file) != SharedProjectFiles.SdkFileName).Prepend(project);

    private static bool HasAppOutputType(string file) =>
        ElementsOf(file, "OutputType").Any(e => appOutputTypes.Contains(e.Value.Trim(), StringComparer.OrdinalIgnoreCase));

    private static bool ReferencesDesktopPackage(string file) =>
        ElementsOf(file, "PackageReference")
            .Any(e => DesktopPackage.Equals(e.Attribute("Include")?.Value.Trim(), StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<XElement> ElementsOf(string file, string name)
    {
        try
        {
            return XDocument.Load(file).Descendants().Where(e => e.Name.LocalName == name);
        }
        catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException)
        {
            // A broken file of another project must not stop the preview.
            return [];
        }
    }
}
