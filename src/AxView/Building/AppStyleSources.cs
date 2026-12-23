using System.Xml;
using System.Xml.Linq;

using AxView.Protocol;
using AxView.Resolution;

namespace AxView.Building;

/// <summary>The theme that a shell app takes from the app file of another app of the repository.</summary>
/// <remarks>
/// The app class of a mobile app is often in the mobile project. A desktop app cannot load that project, but it can load the includes
/// of its app file that point into the library:
/// <code>&lt;Application.Styles&gt;&lt;StyleInclude Source="avares://Ui/Theme.axaml" /&gt;&lt;/Application.Styles&gt;</code>
/// </remarks>
/// <param name="Styles">The avares URIs of the style includes.</param>
/// <param name="Resources">The avares URIs of the resource includes.</param>
/// <param name="ThemeVariant">The value of <c>RequestedThemeVariant</c>: <c>Light</c>, <c>Dark</c>, or null.</param>
internal sealed record AppStyleSources(IReadOnlyList<string> Styles, IReadOnlyList<string> Resources, string? ThemeVariant)
{
    private static readonly AppStyleSources none = new([], [], null);
    private static readonly string[] themeVariants = ["Light", "Dark"];

    /// <summary>Finds the app file with the most includes that point into the library, of the projects that reference the library.</summary>
    /// <param name="libraryProject">The full path of the project of the library.</param>
    /// <returns>The includes of the app file that point into the library or into a project that it references.</returns>
    public static AppStyleSources Find(string libraryProject)
    {
        HashSet<string> assemblies = [.. ProjectReferences.FindProjects([libraryProject]).Append(libraryProject).Select(ProjectAssembly.ReadName)];
        return RepositoryFiles.Find(RepositoryFiles.FindRoot(libraryProject), "*.csproj")
            .Order(StringComparer.Ordinal)
            .Where(project => ProjectReferences.FindProjects([project]).Contains(libraryProject, RepositoryFiles.PathComparer))
            .SelectMany(project => ProjectSources.EnumerateFiles(Path.GetDirectoryName(project)!, "*.axaml"))
            .Select(file => Read(file, assemblies))
            .OfType<AppStyleSources>()
            .OrderByDescending(sources => sources.Styles.Count + sources.Resources.Count)
            .FirstOrDefault() ?? none;
    }

    private static AppStyleSources? Read(string file, HashSet<string> assemblies)
    {
        XElement? root;
        try
        {
            root = XDocument.Load(file).Root;
        }
        catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException)
        {
            // A broken file of another project must not stop the preview of the library.
            return null;
        }

        if (root?.Name.LocalName != "Application")
        {
            return null;
        }

        string? variant = root.Attribute("RequestedThemeVariant")?.Value;
        return new AppStyleSources(
            Includes(root, ["StyleInclude"], assemblies),
            Includes(root, ["ResourceInclude", "MergeResourceInclude"], assemblies),
            themeVariants.Contains(variant) ? variant : null);
    }

    // An include of one theme variant must not apply to the other variant.
    // The host of an avares URI is the name of the assembly. Uri.Host changes the case of the letters.
    private static List<string> Includes(XElement root, HashSet<string> elements, HashSet<string> assemblies) =>
        [.. root.Descendants()
            .Where(e => elements.Contains(e.Name.LocalName) && !e.Ancestors(e.Name.Namespace + "ResourceDictionary.ThemeDictionaries").Any())
            .Select(e => e.Attribute("Source")?.Value)
            .OfType<string>()
            .Where(source => assemblies.Any(name => source.StartsWith($"avares://{name}/", StringComparison.OrdinalIgnoreCase)))];
}
