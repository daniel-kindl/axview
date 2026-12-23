namespace AxView.Resolution;

/// <summary>Finds an executable Avalonia app output that contains a given assembly.</summary>
/// <remarks>
/// A view often lives in a class library. A library output has no runtimeconfig and no platform
/// backend, so the finder searches the repository for an app that ships the library.
/// A Debug output wins over any other output. Among equal outputs, the most recent build wins.
/// </remarks>
internal static class OutputFinder
{
    private const string PlatformMarker = "Avalonia.Desktop.dll";
    private const string PreferredConfiguration = "Debug";

    public static AppOutput Find(string projectPath, string assemblyName)
    {
        string root = RepositoryFiles.FindRoot(projectPath);
        AppOutput? best = null;
        bool bestIsDebug = false;
        DateTime bestTime = DateTime.MinValue;
        foreach (string dll in RepositoryFiles.Find(root, assemblyName + ".dll"))
        {
            AppOutput? candidate = TryRead(Path.GetDirectoryName(dll)!);
            DateTime time = File.GetLastWriteTimeUtc(dll);
            bool isDebug = candidate is not null && IsDebug(candidate.Directory);
            bool isBetter = (isDebug && !bestIsDebug) || (isDebug == bestIsDebug && time > bestTime);
            if (candidate is not null && isBetter)
            {
                best = candidate;
                bestIsDebug = isDebug;
                bestTime = time;
            }
        }

        return best ?? throw new PreviewSetupException(
            $"No built Avalonia app under '{root}' contains '{assemblyName}.dll'. " +
            "Build the app project, or pass --output <dir>.",
            projectPath);
    }

    public static AppOutput FromDirectory(string directory, string assemblyName)
    {
        string full = PhysicalFolder.ResolveProjectFolder(Path.GetFullPath(directory));
        if (!File.Exists(Path.Combine(full, assemblyName + ".dll")))
        {
            throw new PreviewSetupException($"'{full}' does not contain '{assemblyName}.dll'.");
        }

        return TryRead(full) ?? throw new PreviewSetupException(
            $"'{full}' is not an executable Avalonia app output. It needs a runtimeconfig, a deps file, and {PlatformMarker}.");
    }

    private static bool IsDebug(string directory) =>
        directory.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Contains(PreferredConfiguration, StringComparer.OrdinalIgnoreCase);

    private static AppOutput? TryRead(string directory)
    {
        if (!File.Exists(Path.Combine(directory, PlatformMarker)))
        {
            return null;
        }

        foreach (string runtimeConfig in Directory.EnumerateFiles(directory, "*.runtimeconfig.json"))
        {
            AppOutput candidate = AppOutput.FromRuntimeConfig(runtimeConfig);
            if (File.Exists(candidate.DepsFile))
            {
                return candidate;
            }
        }

        return null;
    }
}
