using System.Xml;
using System.Xml.Linq;

namespace AxView.Host.UI;

/// <summary>Finds the files of a project that have no view. A snapshot of all files skips them.</summary>
/// <remarks>
/// These files have no view:
/// <list type="bullet">
/// <item><description>The app file. Its root is <c>Application</c>.</description></item>
/// <item><description>A <c>Styles</c>, <c>Style</c>, or <c>ResourceDictionary</c> root without a <c>Design.PreviewWith</c> element.</description></item>
/// </list>
/// </remarks>
internal static class SnapshotSkip
{
    private const string PreviewElement = "Design.PreviewWith";

    /// <summary>Gives the reason to skip the file.</summary>
    /// <param name="path">The full path of the AXAML file.</param>
    /// <returns>The reason, or null for a file with a view. A file that is not valid or not readable gives null, because its load shows the error.</returns>
    public static string? FindReason(string path)
    {
        try
        {
            XElement? root = XDocument.Load(path).Root;
            return root?.Name.LocalName switch
            {
                "Application" => "The app file has no view.",
                "Styles" or "Style" or "ResourceDictionary" when !root.Elements().Any(e => e.Name.LocalName == PreviewElement) =>
                    $"No {PreviewElement} control.",
                _ => null,
            };
        }
        catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
