using System.Reflection;

using Avalonia.Markup.Xaml;

namespace AxView.Host.Rendering;

/// <summary>Finds the place in the AXAML file that made an object.</summary>
/// <remarks>
/// Avalonia keeps the place only when the loader asks for it. Avalonia 11.0 cannot do this, and a later version can.
/// The host compiles against the first version. Thus it uses reflection.
/// </remarks>
internal static class SourceLines
{
    private const string InfoTypeName = "Avalonia.Markup.Xaml.Diagnostics.XamlSourceInfo";

    private static readonly PropertyInfo? createSourceInfo = typeof(RuntimeXamlLoaderConfiguration).GetProperty("CreateSourceInfo");
    private static readonly PropertyInfo? documentPath = typeof(RuntimeXamlLoaderDocument).GetProperty("Document");
    private static readonly Type? infoType = typeof(RuntimeXamlLoaderConfiguration).Assembly.GetType(InfoTypeName);
    private static readonly MethodInfo? getInfo = infoType?.GetMethod("GetXamlSourceInfo", [typeof(object)]);

    /// <summary>Gets whether the Avalonia version of the target app keeps the place of an object.</summary>
    public static bool IsSupported => createSourceInfo is not null && getInfo is not null;

    /// <summary>Asks the loader to keep the place of each object. Does nothing when the Avalonia version cannot do this.</summary>
    /// <param name="configuration">The configuration of the loader.</param>
    public static void Enable(RuntimeXamlLoaderConfiguration configuration) => createSourceInfo?.SetValue(configuration, true);

    /// <summary>Tells the loader the file of a document. Does nothing when the Avalonia version cannot do this.</summary>
    /// <param name="document">The document of the loader.</param>
    /// <param name="path">The full path of the file.</param>
    public static void SetFile(RuntimeXamlLoaderDocument document, string path) => documentPath?.SetValue(document, path);

    /// <summary>Finds the line of an object.</summary>
    /// <param name="value">The object, for example a control of the preview.</param>
    /// <returns>The place, or null when Avalonia did not keep it.</returns>
    public static SourceLine? Find(object value)
    {
        if (getInfo?.Invoke(null, [value]) is not object info)
        {
            return null;
        }

        string? file = Read(info, "SourceUri") is Uri source ? FileName(source) : null;
        return Read(info, "LineNumber") is int line and > 0 ? new SourceLine(file, line) : null;
    }

    /// <summary>Gives the file name of a document. A relative address has no segments.</summary>
    /// <param name="source">The address that Avalonia keeps.</param>
    public static string FileName(Uri source) =>
        Uri.UnescapeDataString(source.IsAbsoluteUri ? source.Segments[^1] : Path.GetFileName(source.OriginalString));

    private static object? Read(object info, string name) => infoType?.GetProperty(name)?.GetValue(info);
}
