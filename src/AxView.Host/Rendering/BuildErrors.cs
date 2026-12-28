using System.Text.RegularExpressions;

namespace AxView.Host.Rendering;

/// <summary>The compiler errors of a failed build, in a short form: the message, then the file with its line.</summary>
/// <param name="Count">The number of errors.</param>
/// <param name="Text">Two lines for each error, for example <c>; expected</c> and <c>TaskService.cs:42:31  CS1002</c>.</param>
internal sealed partial record BuildErrors(int Count, string Text)
{
    /// <summary>Finds the errors in the text of a failed build.</summary>
    /// <param name="message">The text. MSBuild writes an error as <c>/src/Main.cs(3,1): error CS1002: ; expected [/src/Ui.csproj]</c>.</param>
    /// <param name="projectDirectory">The folder of the project. A file in it shows with its path from this folder.</param>
    /// <returns>The errors, or null when the text has none, for example because the user canceled the build.</returns>
    public static BuildErrors? Find(string message, string projectDirectory)
    {
        // A project with two target frameworks gives each error two times.
        string[] errors = [.. ErrorLine().Matches(message).Select(match => Shorten(match, projectDirectory)).Distinct(StringComparer.Ordinal)];
        return errors.Length == 0 ? null : new BuildErrors(errors.Length, string.Join(Environment.NewLine + Environment.NewLine, errors));
    }

    private static string Shorten(Match match, string projectDirectory)
    {
        string file = match.Groups["file"].Value;
        string relative = Path.GetRelativePath(projectDirectory, file);
        string shown = relative.StartsWith("..", StringComparison.Ordinal) ? file : relative;
        string place = $"{shown}:{match.Groups["line"].Value}:{match.Groups["column"].Value}  {match.Groups["code"].Value}";
        return match.Groups["text"].Value.Trim() + Environment.NewLine + place;
    }

    [GeneratedRegex(
        @"^\s*(?<file>[^\r\n]+?)\((?<line>\d+),(?<column>\d+)(?:,\d+,\d+)?\): error (?<code>\w+): (?<text>[^\r\n]*?)(?: \[[^\]\r\n]+\])?\r?$",
        RegexOptions.Multiline)]
    private static partial Regex ErrorLine();
}
