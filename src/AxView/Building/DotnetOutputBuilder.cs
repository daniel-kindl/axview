using System.Diagnostics;
using System.Text;

using AxView.Hosting;
using AxView.Resolution;

namespace AxView.Building;

/// <summary>Builds the app project of an output with <c>dotnet build</c>.</summary>
/// <remarks>The build uses the configuration of the output, if the output is in the <c>bin</c> folder of the project.</remarks>
internal sealed class DotnetOutputBuilder : IOutputBuilder
{
    private const string BinFolder = "bin";
    private const string ErrorMarker = ": error ";

    /// <summary>Makes the dotnet command line.</summary>
    /// <param name="projectPath">The app project.</param>
    /// <param name="output">The app output that the project builds.</param>
    public static IReadOnlyList<string> Arguments(string projectPath, AppOutput output)
    {
        List<string> args = ["build", projectPath, "--nologo", "--verbosity", "minimal"];
        string relative = Path.GetRelativePath(Path.GetDirectoryName(projectPath)!, output.Directory);
        string[] folders = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if ((folders.Length >= 2) && folders[0].Equals(BinFolder, StringComparison.OrdinalIgnoreCase))
        {
            args.AddRange(["--configuration", folders[1]]);
        }

        return args;
    }

    /// <summary>Makes the start information of the build process.</summary>
    /// <param name="projectPath">The app project.</param>
    /// <param name="output">The app output that the project builds.</param>
    public static ProcessStartInfo StartInfo(string projectPath, AppOutput output) =>
        // The working folder selects the global.json, and thus the SDK. The folder of the user can be in another repository.
        new(DotnetHost.Path(), Arguments(projectPath, output))
        {
            WorkingDirectory = Path.GetDirectoryName(projectPath),
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

    /// <inheritdoc />
    public async Task BuildAsync(AppOutput output, IProgress<string> progress, CancellationToken cancellation)
    {
        string project = ProjectFinder.FindAppProject(output);
        using Process build = new() { StartInfo = StartInfo(project, output) };
        StringBuilder text = new();
        build.OutputDataReceived += (_, e) => Receive(e.Data, text, progress);
        build.ErrorDataReceived += (_, e) => Receive(e.Data, text, progress);
        if (!build.Start())
        {
            throw new PreviewSetupException("Cannot start dotnet build.");
        }

        // The build must not read the standard input of AxView. "axview --mcp" uses it for its protocol.
        build.StandardInput.Close();

        // Read both streams together. A full pipe stops the build.
        build.BeginOutputReadLine();
        build.BeginErrorReadLine();
        try
        {
            await build.WaitForExitAsync(cancellation);
        }
        catch (OperationCanceledException)
        {
            build.Kill(entireProcessTree: true);
            throw new PreviewSetupException($"The build of '{project}' was canceled.");
        }

        if (build.ExitCode != 0)
        {
            throw new PreviewSetupException($"The build of '{project}' failed.{Environment.NewLine}{Errors(text.ToString())}");
        }
    }

    // The process calls this method on worker threads, one time for each line. The last call gives null.
    private static void Receive(string? line, StringBuilder text, IProgress<string> progress)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return;
        }

        lock (text)
        {
            _ = text.AppendLine(line);
        }

        progress.Report(line);
    }

    // MSBuild writes each error two times: during the build and in the summary.
    private static string Errors(string buildOutput)
    {
        string[] lines = buildOutput.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string[] errors = [.. lines
            .Where(line => line.Contains(ErrorMarker, StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)];
        return string.Join(Environment.NewLine, errors.Length > 0 ? errors : lines);
    }
}
