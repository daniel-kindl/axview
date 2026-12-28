using System.Diagnostics;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

using AxView.Protocol;
using AxView.Resolution;

namespace AxView.Building;

/// <summary>Makes a small desktop app for a library that no built desktop app uses. For example, the library of a mobile app.</summary>
/// <remarks>
/// The project of the shell app is in the root folder, not in the repository of the user. It references the library and Avalonia.Desktop.
/// Its app class adds the Fluent theme and the <see cref="AppStyleSources"/>. The host uses that class only when the library has no app class.
/// A shell app stays for the next session. A change of a project file, of the includes of the app file, or of AxView makes it again.
/// One process at a time makes or builds a shell app.
/// </remarks>
/// <param name="root">The folder that contains the shell apps.</param>
/// <param name="facts">Reads the framework and the Avalonia version of the library.</param>
/// <param name="log">Receives a line when the shell app is in use.</param>
internal sealed class ShellApps(string root, IProjectFactsReader facts, TextWriter log)
{
    /// <summary>The assembly name of each shell app.</summary>
    public const string AppName = "AxView.Shell";

    private const int HashLength = 16;
    private const string ProjectFileName = AppName + ".csproj";
    private const string AppFileName = "App.cs";
    private const string ImportsFileName = "imports.txt";
    private const string LockFileName = "build.lock";

    // These characters have a meaning in the Include attribute of MSBuild. The percent sign comes first, because the others become one.
    private const string MsBuildCharacters = "%$@'();?*";

    // A first build with a restore can take some minutes on a slow connection.
    private static readonly TimeSpan lockLimit = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan lockRetryDelay = TimeSpan.FromMilliseconds(100);

    /// <summary>Gets the root folder of the current user.</summary>
    public static string DefaultRoot =>
        PhysicalFolder.Resolve(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AxView", "shell"));

    /// <summary>Tells if the output is the output of a shell app.</summary>
    /// <param name="output">An app output.</param>
    public static bool IsShell(AppOutput output) => output.AppName == AppName;

    /// <summary>Gives the output of the shell app of a library. Makes and builds the shell app when it is new or older than the project files.</summary>
    /// <param name="libraryProject">The project of the library.</param>
    /// <param name="mustBuild">True to build also a shell app that is newer than the project files.</param>
    /// <param name="build">Builds the project of an output.</param>
    /// <param name="cancellation">Stops the work before the build. The build has its own token.</param>
    /// <exception cref="PreviewSetupException">No desktop app can use the library, or the build failed.</exception>
    public async Task<AppOutput> OpenAsync(string libraryProject, bool mustBuild, Func<AppOutput, Task> build, CancellationToken cancellation)
    {
        string fullProject = Path.GetFullPath(libraryProject);
        string directory = Path.Combine(root, FolderNameOf(fullProject));
        try
        {
            _ = Directory.CreateDirectory(directory);
            using FileStream shellLock = await LockAsync(directory, cancellation);
            string appText = AppText(AppStyleSources.Find(fullProject));
            AppOutput? current = FindCurrent(directory, fullProject, appText);
            AppOutput output = current ?? await WriteAsync(directory, fullProject, appText, cancellation);
            if (mustBuild || (current is null))
            {
                await build(output);
            }

            return output;
        }
        catch (Exception ex) when (ex is XmlException or JsonException or KeyNotFoundException or IOException or UnauthorizedAccessException)
        {
            throw new PreviewSetupException($"Cannot make a shell app for '{fullProject}': {ex.Message}");
        }
    }

    /// <summary>Builds a shell app that <see cref="OpenAsync"/> gave. Waits while another AxView builds it.</summary>
    /// <param name="output">The output of the shell app.</param>
    /// <param name="build">Builds the project of an output.</param>
    /// <param name="cancellation">Stops the wait before the build. The build has its own token.</param>
    /// <exception cref="PreviewSetupException">The build failed.</exception>
    public async Task BuildAsync(AppOutput output, Func<AppOutput, Task> build, CancellationToken cancellation)
    {
        using FileStream shellLock = await LockAsync(Path.GetDirectoryName(ProjectFinder.FindAppProject(output))!, cancellation);
        await build(output);
    }

    // The operating system releases the lock when a process stops, also after a crash.
    private async Task<FileStream> LockAsync(string directory, CancellationToken cancellation)
    {
        string file = Path.Combine(directory, LockFileName);
        Stopwatch wait = Stopwatch.StartNew();
        bool isLogged = false;
        while (true)
        {
            if (cancellation.IsCancellationRequested)
            {
                throw new PreviewSetupException($"The preparation of the shell app in '{directory}' was canceled.");
            }

            try
            {
                return new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException ex)
            {
                if (wait.Elapsed > lockLimit)
                {
                    throw new PreviewSetupException($"Cannot lock the shell app in '{directory}': {ex.Message}");
                }
            }

            if (!isLogged)
            {
                await log.WriteLineAsync("axview: another AxView builds the shell app. AxView waits for it.");
                isLogged = true;
            }

            // The next pass sees a cancellation.
            await Task.Delay(lockRetryDelay, CancellationToken.None);
        }
    }

    private async Task<AppOutput> WriteAsync(string directory, string libraryProject, string appText, CancellationToken cancellation)
    {
        // A change of a project file during the restore must make the shell app again. Thus the project gets the time before the restore.
        DateTime start = DateTime.UtcNow;
        ProjectFacts project = await facts.ReadAsync(libraryProject, cancellation);

        // The files belong together. Thus a cancellation does not stop the write.
        string shellProject = Path.Combine(directory, ProjectFileName);
        await File.WriteAllTextAsync(Path.Combine(directory, AppFileName), appText, CancellationToken.None);
        await File.WriteAllLinesAsync(Path.Combine(directory, ImportsFileName), project.ImportedFiles, CancellationToken.None);
        CopySdkFile(libraryProject, directory);
        await File.WriteAllTextAsync(shellProject, ProjectText(libraryProject, project), CancellationToken.None);
        File.SetLastWriteTimeUtc(shellProject, start);

        // The builder finds the project in a folder above the output. Thus the folder of the output must exist.
        AppOutput output = OutputOf(directory, project.TargetFramework);
        _ = Directory.CreateDirectory(output.Directory);
        return output;
    }

    // A build that failed leaves an output that is older than the project. The next session then builds again.
    private static AppOutput? FindCurrent(string directory, string libraryProject, string appText)
    {
        string shellProject = Path.Combine(directory, ProjectFileName);
        string appFile = Path.Combine(directory, AppFileName);
        if (!File.Exists(shellProject) || !File.Exists(appFile) || (File.ReadAllText(appFile) != appText))
        {
            return null;
        }

        if (ReadFramework(shellProject) is not string framework)
        {
            return null;
        }

        AppOutput output = OutputOf(directory, framework);
        string assembly = Path.Combine(output.Directory, AppName + ".dll");
        DateTime projectTime = File.GetLastWriteTimeUtc(shellProject);
        return File.Exists(assembly) && (File.GetLastWriteTimeUtc(assembly) > projectTime) && (projectTime > LastProjectChange(libraryProject, directory))
            ? output
            : null;
    }

    // A process that stops during the write leaves a damaged file. Null makes the shell app again.
    private static string? ReadFramework(string shellProject)
    {
        try
        {
            return XDocument.Load(shellProject).Descendants("TargetFramework").FirstOrDefault()?.Value;
        }
        catch (XmlException)
        {
            return null;
        }
    }

    private static AppOutput OutputOf(string directory, string framework) =>
        AppOutput.FromRuntimeConfig(Path.Combine(directory, "bin", "Debug", framework, AppName + ".runtimeconfig.json"));

    // The module version changes with each new AxView. Thus a new AxView makes each shell app again.
    private static string AppText(AppStyleSources sources) => $$"""
        // AxView {{typeof(ShellApps).Module.ModuleVersionId}}
        using System;
        using Avalonia;
        using Avalonia.Markup.Xaml.Styling;
        using Avalonia.Styling;
        using Avalonia.Themes.Fluent;

        namespace AxView.Shell;

        public sealed class App : Application
        {
            private static readonly Uri baseUri = new("avares://{{AppName}}/");

            public override void Initialize()
            {
                RequestedThemeVariant = ThemeVariant.{{sources.ThemeVariant ?? "Default"}};
                Styles.Add(new FluentTheme());
                foreach (string source in new string[] { {{Literals(sources.Resources)}} })
                {
                    Resources.MergedDictionaries.Add(new ResourceInclude(baseUri) { Source = new Uri(source) });
                }

                foreach (string source in new string[] { {{Literals(sources.Styles)}} })
                {
                    Styles.Add(new StyleInclude(baseUri) { Source = new Uri(source) });
                }
            }
        }

        internal static class Program
        {
            private static void Main()
            {
            }
        }
        """;

    // A JSON string is also a C# string.
    private static string Literals(IEnumerable<string> values) => string.Join(", ", values.Select(value => JsonSerializer.Serialize(value)));

    // NuGet starts the search for its config files in the folder of the library. Thus the private feeds of the library apply.
    private static string ProjectText(string libraryProject, ProjectFacts project) => $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <OutputType>Exe</OutputType>
            <UseAppHost>false</UseAppHost>
            <TargetFramework>{project.TargetFramework}</TargetFramework>
            <ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally>
            <RestoreRootConfigDirectory>{Escape(Path.GetDirectoryName(libraryProject)!)}</RestoreRootConfigDirectory>
          </PropertyGroup>
          <ItemGroup>
            <ProjectReference Include="{Escape(libraryProject)}" />
            <PackageReference Include="Avalonia.Desktop" Version="{project.AvaloniaVersion}" />
            <PackageReference Include="Avalonia.Themes.Fluent" Version="{project.AvaloniaVersion}" />
          </ItemGroup>
        </Project>
        """;

    private static string Escape(string path)
    {
        string escaped = MsBuildCharacters.Aggregate(
            path, (text, character) => text.Replace(character.ToString(), $"%{(int)character:X2}", StringComparison.Ordinal));
        return SecurityElement.Escape(escaped);
    }

    // The shell app must build with the SDK of the library.
    private static void CopySdkFile(string libraryProject, string directory)
    {
        string target = Path.Combine(directory, SharedProjectFiles.SdkFileName);
        File.Delete(target);
        string? source = SharedProjectFiles.FindAbove(libraryProject)
            .FirstOrDefault(file => Path.GetFileName(file) == SharedProjectFiles.SdkFileName);
        if (source is not null)
        {
            File.Copy(source, target);
        }
    }

    // A new framework or a new Avalonia version is in one of these files.
    // The shell folder has the list of the imports that only MSBuild knows. A run of MSBuild for each start takes too long.
    private static DateTime LastProjectChange(string projectPath, string directory)
    {
        string importsFile = Path.Combine(directory, ImportsFileName);
        string[] recorded = File.Exists(importsFile) ? File.ReadAllLines(importsFile) : [];
        if (!recorded.All(File.Exists))
        {
            // A deleted import is a change too. The next list does not have it.
            return DateTime.MaxValue;
        }

        return ProjectImports.FindAll(
            ProjectReferences.FindProjects([projectPath])
                .Prepend(projectPath)
                .SelectMany(project => SharedProjectFiles.FindAbove(project).Prepend(project)))
            .Concat(recorded)
            .Max(File.GetLastWriteTimeUtc);
    }

    private static string FolderNameOf(string projectPath) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(projectPath)))[..HashLength];
}
