using System.Reflection;

namespace AxView.Host.Rendering;

/// <summary>Gives the text that the host shows for an exception of the user's XAML or code.</summary>
internal static class ExceptionText
{
    /// <summary>Gives the type name and the message. A reflection call shows its inner exception.</summary>
    /// <param name="ex">The exception to describe.</param>
    public static string Describe(Exception ex)
    {
        Exception shown = ex is TargetInvocationException { InnerException: { } inner } ? inner : ex;
        return $"{shown.GetType().Name}: {shown.Message}";
    }

    /// <summary>Gives the path of the file in its project, the type name, and the message.</summary>
    /// <param name="projectDirectory">The folder of the project of the file.</param>
    /// <param name="path">The file that has the error.</param>
    /// <param name="ex">The exception to describe.</param>
    public static string DescribeFile(string projectDirectory, string path, Exception ex) =>
        $"{Path.GetRelativePath(projectDirectory, path)}: {Describe(ex)}";

    /// <summary>Joins the texts, one per line.</summary>
    /// <param name="texts">The texts. Null items are skipped.</param>
    /// <returns>The joined text, or null when there is none.</returns>
    public static string? Join(params IEnumerable<string?> texts)
    {
        string[] found = [.. texts.OfType<string>()];
        return found.Length == 0 ? null : string.Join(Environment.NewLine, found);
    }
}
