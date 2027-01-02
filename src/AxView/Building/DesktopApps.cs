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
    private const string TestPackage = "Microsoft.NET.Test.Sdk";

    private static readonly string[] appOutputTypes = ["Exe", "WinExe"];

    /// <summary>Finds the desktop apps of the repository that can show the views of the project. They have the real styles.</summary>
    /// <param name="viewProject">The project of the view.</param>
    /// <returns>
    /// Only the project when it is a desktop app. Else each desktop app that references it, in the order of the paths.
    /// A test project can be such an app too. It is in the result only when there is no other app.
    /// </returns>
    public static IReadOnlyList<string> FindAppsFor(string viewProject)
    {
        string fullProject = Path.GetFullPath(viewProject);
        if (IsAppFor(fullProject, fullProject))
        {
            return [fullProject];
        }

        string[] apps = [.. RepositoryFiles.Find(RepositoryFiles.FindRoot(fullProject), "*.csproj")
            .Where(project => IsAppFor(project, fullProject))
            .Order(FilePaths.Comparer)];
        string[] realApps = [.. apps.Where(app => !FilesOf(app).Any(file => ReferencesPackage(file, TestPackage)))];
        return realApps.Length > 0 ? realApps : apps;
    }

    private static bool IsAppFor(string project, string viewProject)
    {
        IReadOnlyList<string> references = ProjectReferences.FindProjects([project]);
        return (FilePaths.Comparer.Equals(project, viewProject) || references.Contains(viewProject, FilePaths.Comparer))
            && FilesOf(project).Any(HasAppOutputType)
            && references.Prepend(project).SelectMany(FilesOf).Any(file => ReferencesPackage(file, DesktopPackage));
    }

    private static IEnumerable<string> FilesOf(string project) =>
        SharedProjectFiles.FindAbove(project).Where(file => Path.GetFileName(file) != SharedProjectFiles.SdkFileName).Prepend(project);

    private static bool HasAppOutputType(string file) =>
        ElementsOf(file, "OutputType").Any(e => appOutputTypes.Contains(e.Value.Trim(), StringComparer.OrdinalIgnoreCase));

    private static bool ReferencesPackage(string file, string package) =>
        ElementsOf(file, "PackageReference")
            .Any(e => package.Equals(e.Attribute("Include")?.Value.Trim(), StringComparison.OrdinalIgnoreCase));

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
