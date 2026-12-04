namespace AxView.Packages;

/// <summary>Runs the NuGet commands of the .NET SDK.</summary>
internal interface INuGetCommands
{
    /// <summary>Returns the global packages folder that NuGet uses, or null when NuGet does not give it.</summary>
    /// <remarks>NuGet reads the <c>NUGET_PACKAGES</c> variable and the <c>globalPackagesFolder</c> setting of its config files.</remarks>
    string? GetGlobalPackagesFolder();

    /// <summary>Restores the package of the exact version.</summary>
    /// <param name="packageId">The package.</param>
    /// <param name="version">The exact version.</param>
    /// <exception cref="Resolution.PreviewSetupException">The restore fails.</exception>
    void Restore(string packageId, string version);
}
