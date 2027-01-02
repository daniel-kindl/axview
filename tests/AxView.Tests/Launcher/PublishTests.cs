using System.Diagnostics;
using System.IO.Compression;

using AxView.Hosting;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class PublishTests
{
    private const string ToolFolder = "tools/net10.0/any/";
    private const string RuntimesFolder = ToolFolder + "runtimes/";
    private const string SolutionFileName = "AxView.sln";

    // The launcher window runs on these platforms. The preview uses the native libraries of the app.
    private static readonly string[] launcherPlatforms = ["linux-arm64", "linux-x64", "osx", "win-arm64", "win-x64"];

    [Fact]
    public async Task Publish_PutsEachHostBuildInItsHostFolderAsync()
    {
        using TempDir publish = new();

        await RunOnLauncherAsync("publish", publish.Path);

        Assert.True(File.Exists(Path.Combine(publish.Path, "host", "AxView.Host.dll")));
        Assert.True(File.Exists(Path.Combine(publish.Path, "host12", "AxView.Host.dll")));
    }

    [Fact]
    public async Task Pack_WritesAToolWithEachHostBuildAsync()
    {
        using TempDir package = new();

        await RunOnLauncherAsync("pack", package.Path);

        string file = Assert.Single(Directory.GetFiles(package.Path, "axview.*.nupkg"));
        using ZipArchive archive = await ZipFile.OpenReadAsync(file, TestContext.Current.CancellationToken);
        IReadOnlyList<string> entries = [.. archive.Entries.Select(entry => entry.FullName)];
        Assert.Contains(ToolFolder + "DotnetToolSettings.xml", entries);
        Assert.Contains(ToolFolder + "axview.dll", entries);
        Assert.Contains(ToolFolder + "host/AxView.Host.dll", entries);
        Assert.Contains(ToolFolder + "host12/AxView.Host.dll", entries);
        Assert.Contains("PACKAGE.md", entries);
        using StreamReader manifest = new(await archive.GetEntry("axview.nuspec")!.OpenAsync(TestContext.Current.CancellationToken));
        Assert.Contains("<license type=\"expression\">MIT</license>", await manifest.ReadToEndAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
        Assert.DoesNotContain(entries, entry => entry.StartsWith(ToolFolder + "runtimes/", StringComparison.Ordinal) && entry.EndsWith(".pdb", StringComparison.Ordinal));
        IEnumerable<string> platforms = entries
            .Where(entry => entry.StartsWith(RuntimesFolder, StringComparison.Ordinal) && entry.Contains("/native/", StringComparison.Ordinal))
            .Select(entry => entry[RuntimesFolder.Length..].Split('/')[0]);
        Assert.Equal(launcherPlatforms, platforms.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
        using StreamReader dependencies = new(await archive.GetEntry(ToolFolder + "axview.deps.json")!.OpenAsync(TestContext.Current.CancellationToken));
        Assert.DoesNotContain(".pdb", await dependencies.ReadToEndAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
        Assert.Equal(entries.Count, entries.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    private static async Task RunOnLauncherAsync(string command, string outputDirectory)
    {
        string launcherProject = Path.Combine(SolutionDirectory(), "src", "AxView");
        ProcessStartInfo info = new(DotnetHost.Path())
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (string argument in new[] { command, launcherProject, "-c", "Release", "-o", outputDirectory, "--nologo" })
        {
            info.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(info)!;
        Task<string> output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        Task<string> error = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.True(process.ExitCode == 0, await output + await error);
    }

    private static string SolutionDirectory()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException($"No {SolutionFileName} above {AppContext.BaseDirectory}.");
    }
}
