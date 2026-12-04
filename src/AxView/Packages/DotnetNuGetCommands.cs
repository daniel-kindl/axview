using System.Diagnostics;

using AxView.Hosting;
using AxView.Resolution;

namespace AxView.Packages;

/// <summary>Runs the NuGet commands with the <c>dotnet</c> muxer.</summary>
/// <remarks>Both commands run in the same AxView folder, so that they read the same NuGet config files.</remarks>
internal sealed class DotnetNuGetCommands : INuGetCommands
{
    /// <summary>The label of the folder line in the output of <c>dotnet nuget locals global-packages --list</c>.</summary>
    private const string GlobalPackagesLabel = "global-packages:";

    /// <summary>Returns the folder from the output of <c>dotnet nuget locals global-packages --list</c>, or null.</summary>
    /// <param name="output">The output. It has the line <c>global-packages: &lt;folder&gt;</c>.</param>
    public static string? ParseGlobalPackagesFolder(string output)
    {
        string? line = output
            .Split('\n')
            .Select(text => text.Trim())
            .FirstOrDefault(text => text.StartsWith(GlobalPackagesLabel, StringComparison.Ordinal));
        string? folder = line?[GlobalPackagesLabel.Length..].Trim();
        return string.IsNullOrEmpty(folder) ? null : folder;
    }

    /// <inheritdoc />
    public string? GetGlobalPackagesFolder()
    {
        string dir = RestoreRoot();
        _ = Directory.CreateDirectory(dir);
        ProcessStartInfo info = new(DotnetHost.Path())
        {
            WorkingDirectory = dir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        info.ArgumentList.Add("nuget");
        info.ArgumentList.Add("locals");
        info.ArgumentList.Add("global-packages");
        info.ArgumentList.Add("--list");
        using Process? process = Process.Start(info);
        if (process is null)
        {
            return null;
        }

        // Read the error stream at the same time, so that a full pipe does not block the process.
        Task<string> error = process.StandardError.ReadToEndAsync();
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        _ = error.Result;
        return process.ExitCode == 0 ? ParseGlobalPackagesFolder(output) : null;
    }

    /// <inheritdoc />
    public void Restore(string packageId, string version)
    {
        string dir = Path.Combine(RestoreRoot(), packageId, version);
        _ = Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "restore.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
                <ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="{packageId}" Version="[{version}]" />
              </ItemGroup>
            </Project>
            """);

        Console.Error.WriteLine($"axview: restoring {packageId} {version} ...");
        ProcessStartInfo info = new(DotnetHost.Path()) { WorkingDirectory = dir, UseShellExecute = false };
        info.ArgumentList.Add("restore");
        info.ArgumentList.Add("--nologo");
        using Process process = Process.Start(info) ?? throw new PreviewSetupException("Cannot start 'dotnet restore'.");
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new PreviewSetupException($"'dotnet restore' of {packageId} {version} failed.");
        }
    }

    private static string RestoreRoot() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AxView", "package-restore");
}
