using System.Diagnostics;
using System.Text.Json;

using AxView.Hosting;
using AxView.Protocol;
using AxView.Resolution;

namespace AxView.Building;

/// <summary>Reads the facts of a project with <c>dotnet msbuild</c> and from the assets file of NuGet.</summary>
/// <remarks>
/// MSBuild writes the properties as JSON:
/// <code>{ "Properties": { "TargetFramework": "net10.0", "TargetFrameworks": "", "MSBuildProjectExtensionsPath": "/src/Ui/obj/",
/// "BundledNETCoreAppTargetFrameworkVersion": "10.0" } }</code>
/// NuGet writes <c>project.assets.json</c> to the extensions path. The property <c>ProjectAssetsFile</c> is empty for a project with
/// more than one framework. The assets file has an object <c>targets</c> with one object for each framework.
/// Each name in that object is <c>package/version</c>.
/// </remarks>
internal sealed class DotnetProjectFactsReader : IProjectFactsReader
{
    private const string AvaloniaLibraryPrefix = "Avalonia/";
    private const string AssetsFileName = "project.assets.json";

    private const string StandardPrefix = "netstandard";

    // The version of .NET that belongs to the SDK, for example 10.0.
    private const string SdkFrameworkProperty = "BundledNETCoreAppTargetFrameworkVersion";

    /// <inheritdoc />
    public async Task<ProjectFacts> ReadAsync(string projectPath, CancellationToken cancellation)
    {
        string[] arguments =
        [
            "msbuild", projectPath, "-nologo", "-t:Restore",
            "-getProperty:TargetFramework", "-getProperty:TargetFrameworks", "-getProperty:MSBuildProjectExtensionsPath",
            $"-getProperty:{SdkFrameworkProperty}",
        ];

        string output = await RunAsync(projectPath, arguments, "restore", cancellation);
        ProjectFacts facts = Parse(projectPath, output, File.ReadAllText);
        return facts with { ImportedFiles = await ReadImportsAsync(projectPath, facts.TargetFramework, cancellation) };
    }

    /// <summary>Gives the files of a project that MSBuild wrote as one file with <c>-preprocess</c>.</summary>
    /// <remarks>A comment before the content of each file has the full path of the file on its own line. A file that a build writes is skipped.</remarks>
    /// <param name="projectPath">The full path of the project file.</param>
    /// <param name="text">The text that MSBuild writes.</param>
    /// <returns>Each file once, also the project file.</returns>
    public static IReadOnlyList<string> ParseImports(string projectPath, string text)
    {
        string directory = Path.GetDirectoryName(projectPath)!;
        return [.. text.Split('\n')
            .Select(line => line.Trim())
            .Where(Path.IsPathFullyQualified)
            .Select(FindFile)
            .OfType<string>()
            .Where(file => !ProjectImports.IsBuildFile(directory, file))
            .Distinct(FilePaths.Comparer)];
    }

    // An XML comment cannot have two hyphens together. Thus MSBuild writes my__repo for my--repo.
    private static string? FindFile(string path)
    {
        if (File.Exists(path) || !path.Contains("__", StringComparison.Ordinal))
        {
            return File.Exists(path) ? path : null;
        }

        string found = Path.GetPathRoot(path)!;
        foreach (string name in path[found.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            string next = Path.Combine(found, name);
            if (!Path.Exists(next))
            {
                next = !Directory.Exists(found) ? next : Directory.EnumerateFileSystemEntries(found)
                    .FirstOrDefault(entry => Path.GetFileName(entry).Replace("--", "__", StringComparison.Ordinal) == name) ?? next;
            }

            found = next;
        }

        return File.Exists(found) ? found : null;
    }

    /// <summary>Makes the facts from the MSBuild output and the assets file.</summary>
    /// <param name="projectPath">The project file, for the messages.</param>
    /// <param name="propertiesJson">The JSON that MSBuild writes.</param>
    /// <param name="readFile">Reads the assets file.</param>
    /// <exception cref="PreviewSetupException">The project has no framework for a desktop app, or no Avalonia package.</exception>
    public static ProjectFacts Parse(string projectPath, string propertiesJson, Func<string, string> readFile)
    {
        using JsonDocument document = JsonDocument.Parse(propertiesJson);
        JsonElement properties = document.RootElement.GetProperty("Properties");
        string[] frameworks = $"{properties.GetProperty("TargetFramework").GetString()};{properties.GetProperty("TargetFrameworks").GetString()}"
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string sdkFramework = $"net{properties.GetProperty(SdkFrameworkProperty).GetString()}";
        string framework = SelectFramework(frameworks, sdkFramework) ?? throw new PreviewSetupException(
            $"'{projectPath}' has no target framework for a desktop app, only '{string.Join(';', frameworks)}'. " +
            "Move the view to a library with a framework such as net10.0.");

        string assetsFile = Path.Combine(properties.GetProperty("MSBuildProjectExtensionsPath").GetString()!, AssetsFileName);
        using JsonDocument assets = JsonDocument.Parse(readFile(assetsFile));
        JsonProperty[] targets = [.. assets.RootElement.GetProperty("targets").EnumerateObject()];

        // Each framework can have its own version of Avalonia. Only a .NET Standard library has no target for the selected framework.
        string library = targets.Where(target => target.Name == framework).Concat(targets)
            .SelectMany(target => target.Value.EnumerateObject())
            .Select(item => item.Name)
            .FirstOrDefault(name => name.StartsWith(AvaloniaLibraryPrefix, StringComparison.OrdinalIgnoreCase))
            ?? throw new PreviewSetupException($"'{projectPath}' does not reference the Avalonia package.");
        return new ProjectFacts(framework, library[AvaloniaLibraryPrefix.Length..]);
    }

    // An evaluation takes about 0.6 s. Thus only a project with an import that AxView cannot follow gets one.
    // The restore ran before. Thus the search for the referenced projects can use its file.
    private static async Task<IReadOnlyList<string>> ReadImportsAsync(string libraryProject, string framework, CancellationToken cancellation)
    {
        List<string> files = [];
        foreach (string project in ProjectReferences.FindProjects([libraryProject]).Prepend(libraryProject))
        {
            if (ProjectImports.HasUnknown(SharedProjectFiles.FindAbove(project).Prepend(project)))
            {
                // Without a framework, MSBuild skips the imports of one framework in a project with more than one.
                string[] selected = project == libraryProject ? [$"-p:TargetFramework={framework}"] : [];
                string text = await RunAsync(project, ["msbuild", project, "-nologo", "-preprocess", .. selected], "evaluation", cancellation);
                files.AddRange(ParseImports(project, text));
            }
        }

        return [.. files.Distinct(FilePaths.Comparer)];
    }

    private static async Task<string> RunAsync(
        string projectPath, IEnumerable<string> arguments, string step, CancellationToken cancellation)
    {
        // The folder of the project selects its global.json and its NuGet config.
        ProcessStartInfo info = new(DotnetHost.Path(), arguments)
        {
            WorkingDirectory = Path.GetDirectoryName(projectPath),
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        string canceled = $"The {step} of '{projectPath}' was canceled.";
        if (cancellation.IsCancellationRequested)
        {
            throw new PreviewSetupException(canceled);
        }

        using Process process = Process.Start(info) ?? throw new PreviewSetupException("Cannot start dotnet msbuild.");

        // The command must not read the standard input of AxView. "axview --mcp" uses it for its protocol.
        process.StandardInput.Close();
        Task<string> error = process.StandardError.ReadToEndAsync(CancellationToken.None);
        string output;
        try
        {
            output = await process.StandardOutput.ReadToEndAsync(cancellation);
            await process.WaitForExitAsync(cancellation);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new PreviewSetupException(canceled);
        }

        return process.ExitCode == 0
            ? output
            : throw new PreviewSetupException($"The {step} of '{projectPath}' failed.{Environment.NewLine}{output}{await error}".TrimEnd());
    }

    // A framework with a platform, such as net10.0-android, cannot run in a desktop app. The newest of the others wins.
    // A library for .NET Standard runs on each .NET. The SDK of the library can build its own .NET, but not a later one.
    private static string? SelectFramework(string[] frameworks, string sdkFramework) =>
        frameworks.Where(name => VersionOf(name) is not null).MaxBy(VersionOf)
            ?? (frameworks.Any(name => name.StartsWith(StandardPrefix, StringComparison.OrdinalIgnoreCase)) ? sdkFramework : null);

    // Gives null for each name that is not of the form net10.0, such as net48, netcoreapp3.1, and net10.0-ios.
    private static Version? VersionOf(string framework) =>
        framework.StartsWith("net", StringComparison.OrdinalIgnoreCase) && Version.TryParse(framework["net".Length..], out Version? version)
            ? version
            : null;
}
