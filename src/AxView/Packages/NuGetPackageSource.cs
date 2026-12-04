using System.Diagnostics.CodeAnalysis;

using AxView.Resolution;

namespace AxView.Packages;

/// <summary>Takes the assembly of a package from the NuGet cache. Restores the package into the cache if it is missing.</summary>
/// <remarks>Apps do not usually ship the XAML loader, so the launcher cannot take it from the app output.</remarks>
/// <param name="commands">The NuGet commands.</param>
/// <param name="packagesVariable">The value of the <c>NUGET_PACKAGES</c> variable, or null.</param>
/// <param name="defaultPackagesFolder">The default global packages folder of NuGet.</param>
internal sealed class NuGetPackageSource(INuGetCommands commands, string? packagesVariable, string defaultPackagesFolder) : IPackageSource
{
    private static readonly string[] preferredTargets = ["net8.0", "net6.0", "netstandard2.0"];

    /// <summary>Creates the source for the NuGet setup of the user.</summary>
    public NuGetPackageSource()
        : this(
            new DotnetNuGetCommands(),
            Environment.GetEnvironmentVariable("NUGET_PACKAGES"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages"))
    {
    }

    /// <summary>Returns the assembly of the package of the exact version in the packages folder, or null.</summary>
    /// <param name="packagesRoot">The NuGet global packages folder.</param>
    /// <param name="packageId">The package. Its assembly has the same name.</param>
    /// <param name="version">The Avalonia version.</param>
    [SuppressMessage("Globalization", "CA1308", Justification = "The NuGet cache uses lowercase folder names.")]
    public static string? FindInCache(string packagesRoot, string packageId, string version)
    {
        string lib = Path.Combine(packagesRoot, packageId.ToLowerInvariant(), version.ToLowerInvariant(), "lib");
        return preferredTargets
            .Select(tfm => Path.Combine(lib, tfm, packageId + ".dll"))
            .FirstOrDefault(File.Exists);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Without <c>NUGET_PACKAGES</c>, the source looks in the default folder first, because that needs no process.
    /// Then it asks NuGet for its folder, so that a <c>globalPackagesFolder</c> setting applies.
    /// </remarks>
    public string Find(string packageId, string avaloniaVersion)
    {
        if (!string.IsNullOrWhiteSpace(packagesVariable))
        {
            return FindOrRestore(packagesVariable, packageId, avaloniaVersion);
        }

        string? cached = FindInCache(defaultPackagesFolder, packageId, avaloniaVersion);
        return cached ?? FindOrRestore(commands.GetGlobalPackagesFolder() ?? defaultPackagesFolder, packageId, avaloniaVersion);
    }

    private string FindOrRestore(string packagesRoot, string packageId, string avaloniaVersion)
    {
        string? cached = FindInCache(packagesRoot, packageId, avaloniaVersion);
        if (cached is not null)
        {
            return cached;
        }

        commands.Restore(packageId, avaloniaVersion);
        return FindInCache(packagesRoot, packageId, avaloniaVersion)
            ?? throw new PreviewSetupException($"Restore did not produce {packageId} {avaloniaVersion} in '{packagesRoot}'.");
    }
}
