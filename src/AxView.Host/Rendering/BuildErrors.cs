using System.Text.RegularExpressions;

namespace AxView.Host.Rendering;

/// <summary>The compiler errors of a failed build, in a short form: the message, then the file with its line.</summary>
/// <param name="Count">The number of errors.</param>
/// <param name="Text">Two lines for each error, for example <c>; expected</c> and <c>TaskService.cs:42:31  CS1002</c>.</param>
internal sealed partial record BuildErrors(int Count, string Text)
{
    private const string ErrorMarker = ": error ";

    /// <summary>Finds the errors in the text of a failed build.</summary>
    /// <param name="message">The text. MSBuild writes an error as <c>/src/Main.cs(3,1): error CS1002: ; expected [/src/Ui.csproj]</c>.</param>
    /// <param name="projectDirectory">The folder of the project. A file in it shows with its path from this folder.</param>
    /// <returns>The errors, or null when the text has none, for example because the user canceled the build.</returns>
    public static BuildErrors? Find(string message, string projectDirectory)
    {
        // A project with two target frameworks gives each error two times.
        string[] errors = [.. message.Split('\n')
            .Where(line => line.Contains(ErrorMarker, StringComparison.Ordinal))
            .Select(line => Shorten(line.Trim(), projectDirectory))
            .Distinct(StringComparer.Ordinal)];
        return errors.Length == 0 ? null : new BuildErrors(errors.Length, string.Join(Environment.NewLine + Environment.NewLine, errors));
    }

    // The compiler and NuGet also write errors without a line: "CSC : error CS0006: ..." and "/src/Ui.csproj : error NU1101: ...".
    private static string Shorten(string line, string projectDirectory)
    {
        Match match = ErrorLine().Match(line);
        if (!match.Success)
        {
            return line;
        }

        string origin = match.Groups["origin"].Value;
        string relative = Path.IsPathRooted(origin) ? Path.GetRelativePath(projectDirectory, origin) : origin;
        string shown = relative.StartsWith("..", StringComparison.Ordinal) ? origin : relative;
        string[] numbers = [.. new[] { match.Groups["line"], match.Groups["column"] }.Where(group => group.Success).Select(group => group.Value)];
        return $"{match.Groups["text"].Value}{Environment.NewLine}{string.Join(':', numbers.Prepend(shown))}  {match.Groups["code"].Value}";
    }

    [GeneratedRegex(@"^(?<origin>.+?)(?:\((?<line>\d+)(?:,(?<column>\d+))?(?:,\d+,\d+)?\))? ?: error (?<code>\w+): (?<text>.*?)(?: \[[^\]]+\])?$")]
    private static partial Regex ErrorLine();
}
