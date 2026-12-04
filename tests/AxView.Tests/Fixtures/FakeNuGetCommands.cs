using System.Diagnostics.CodeAnalysis;

using AxView.Packages;

namespace AxView.Tests.Fixtures;

/// <summary>NuGet commands that give a fixed global packages folder, and that restore a package by writing its assembly.</summary>
internal sealed class FakeNuGetCommands(string? globalPackagesFolder) : INuGetCommands
{
    /// <summary>The folder that <see cref="GetGlobalPackagesFolder" /> gives.</summary>
    public string? GlobalPackagesFolder { get; } = globalPackagesFolder;

    public int FolderRequests { get; private set; }

    public List<string> Restores { get; } = [];

    /// <summary>The folder where a restore writes the assembly, or null for a restore that writes nothing.</summary>
    public string? RestoreTarget { get; init; } = globalPackagesFolder;

    public string? GetGlobalPackagesFolder()
    {
        FolderRequests += 1;
        return GlobalPackagesFolder;
    }

    public void Restore(string packageId, string version)
    {
        Restores.Add($"{packageId} {version}");
        if (RestoreTarget is not null)
        {
            _ = WriteAssembly(RestoreTarget, packageId, version);
        }
    }

    /// <summary>Writes the net8.0 assembly of the package into a packages folder, as a restore does.</summary>
    [SuppressMessage("Globalization", "CA1308", Justification = "The NuGet cache uses lowercase folder names.")]
    public static string WriteAssembly(string packagesFolder, string packageId, string version)
    {
        string dll = Path.Combine(packagesFolder, packageId.ToLowerInvariant(), version, "lib", "net8.0", packageId + ".dll");
        _ = Directory.CreateDirectory(Path.GetDirectoryName(dll)!);
        File.WriteAllText(dll, string.Empty);
        return dll;
    }
}
