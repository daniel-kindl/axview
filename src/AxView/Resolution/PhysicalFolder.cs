namespace AxView.Resolution;

/// <summary>Gives the path of a folder without symbolic links.</summary>
/// <remarks>
/// A terminal and <c>dotnet build</c> use this path for the current folder. MSBuild keeps full paths in the <c>obj</c> folder.
/// A build with another path of the same folder, for example <c>/home/ada</c> and <c>/var/home/ada</c>, deletes the output or fails.
/// </remarks>
internal static class PhysicalFolder
{
    /// <summary>Replaces each symbolic link in the path of the project folder that contains the file or folder.</summary>
    /// <remarks>A link inside the project stays, for example a <c>bin</c> folder on another disk. Its target can be in no project.</remarks>
    /// <param name="path">The full path of a file or a folder. It can be in no project.</param>
    public static string ResolveProjectFolder(string path)
    {
        for (string? folder = Path.GetDirectoryName(path); folder is not null; folder = Path.GetDirectoryName(folder))
        {
            if (Directory.Exists(folder) && Directory.EnumerateFiles(folder, "*.csproj").Any())
            {
                return Path.Combine(Resolve(folder), Path.GetRelativePath(folder, path));
            }
        }

        return path;
    }

    /// <summary>Replaces each symbolic link in the path. A part that does not exist stays the same.</summary>
    /// <param name="directory">The path of a folder.</param>
    public static string Resolve(string directory)
    {
        string full = Path.GetFullPath(directory);
        if (OperatingSystem.IsWindows())
        {
            // Windows keeps the path of the user as the current folder.
            return full;
        }

        string resolved = Path.GetPathRoot(full)!;
        foreach (string name in full[resolved.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            string next = Path.Combine(resolved, name);
            FileSystemInfo? target = Directory.Exists(next) ? Directory.ResolveLinkTarget(next, returnFinalTarget: true) : null;

            // The path of the target can contain other links.
            resolved = target is null ? next : Resolve(target.FullName);
        }

        return resolved;
    }
}
