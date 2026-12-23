using System.Xml;
using System.Xml.Linq;

namespace AxView.Protocol;

/// <summary>Reads the name of the assembly that a project builds.</summary>
internal static class ProjectAssembly
{
    /// <summary>Gives the <c>AssemblyName</c> of the project file, or the file name without the extension.</summary>
    /// <param name="projectPath">A .csproj file.</param>
    /// <remarks>A name with an MSBuild property, such as <c>$(Name)</c>, is not a name that this method can read.</remarks>
    public static string ReadName(string projectPath)
    {
        XDocument doc = XDocument.Load(projectPath);
        string? name = doc.Descendants()
            .Where(e => e.Name.LocalName == "AssemblyName")
            .Select(e => e.Value.Trim())
            .LastOrDefault(v => v.Length > 0 && !v.Contains("$(", StringComparison.Ordinal));
        return name ?? Path.GetFileNameWithoutExtension(projectPath);
    }

    /// <summary>Gives the same name as <see cref="ReadName"/>. A broken project file gives the file name without the extension.</summary>
    /// <param name="projectPath">A .csproj file.</param>
    /// <remarks>The user can be in the middle of an edit of the file. The build of the project reports the problem.</remarks>
    public static string ReadNameOrFileName(string projectPath)
    {
        try
        {
            return ReadName(projectPath);
        }
        catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException)
        {
            return Path.GetFileNameWithoutExtension(projectPath);
        }
    }
}
