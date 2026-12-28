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
        ProcessStartInfo info = new(DotnetHost.Path(), ["nuget", "locals", "global-packages", "--list"])
        {
            WorkingDirectory = dir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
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
        ProcessStartInfo info = new(DotnetHost.Path(), ["restore", "--nologo"]) { WorkingDirectory = dir, UseShellExecute = false };
        if (Run(info, Console.Error) != 0)
        {
            throw new PreviewSetupException($"'dotnet restore' of {packageId} {version} failed.");
        }
    }

    /// <summary>Runs a command and writes its output to one writer.</summary>
    /// <remarks>
    /// The command does not get the standard streams of AxView, because <c>axview --mcp</c> uses them for its protocol.
    /// </remarks>
    /// <param name="info">The start information. The method sets the redirection of the streams.</param>
    /// <param name="output">Gets the lines of both output streams.</param>
    /// <returns>The exit code.</returns>
    public static int Run(ProcessStartInfo info, TextWriter output)
    {
        info.RedirectStandardInput = true;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        TextWriter lines = TextWriter.Synchronized(output);

        // The last call gives null.
        void Receive(object sender, DataReceivedEventArgs e)
        {
            if (e.Data is string line)
            {
                lines.WriteLine(line);
            }
        }

        using Process process = Process.Start(info)
            ?? throw new PreviewSetupException($"Cannot start '{Path.GetFileName(info.FileName)} {string.Join(' ', info.ArgumentList)}'.");
        process.StandardInput.Close();
        process.OutputDataReceived += Receive;
        process.ErrorDataReceived += Receive;
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();
        return process.ExitCode;
    }

    private static string RestoreRoot() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AxView", "package-restore");
}
