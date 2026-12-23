namespace AxView.Resolution;

/// <summary>Finds the files that MSBuild or the SDK reads for each project below their folder.</summary>
internal static class SharedProjectFiles
{
    /// <summary>The name of the file that selects the SDK.</summary>
    public const string SdkFileName = "global.json";

    private static readonly string[] names =
        ["Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", SdkFileName];

    /// <summary>Gives the shared files in the folder of the project and in the folders above it. The nearest file comes first.</summary>
    /// <param name="projectPath">The full path of the project file.</param>
    public static IEnumerable<string> FindAbove(string projectPath)
    {
        for (DirectoryInfo? directory = Directory.GetParent(projectPath); directory is not null; directory = directory.Parent)
        {
            foreach (string file in names.Select(name => Path.Combine(directory.FullName, name)).Where(File.Exists))
            {
                yield return file;
            }
        }
    }
}
