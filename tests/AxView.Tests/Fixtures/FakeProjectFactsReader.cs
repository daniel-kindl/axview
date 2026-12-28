using AxView.Building;
using AxView.Resolution;

namespace AxView.Tests.Fixtures;

/// <summary>A facts reader that gives fixed facts and records each read.</summary>
/// <param name="error">If set, each read fails with this message.</param>
internal sealed class FakeProjectFactsReader(string? error = null) : IProjectFactsReader
{
    private readonly List<string> reads = [];

    /// <summary>The projects that callers read, in order.</summary>
    public IReadOnlyList<string> Reads => reads;

    /// <summary>The target framework of the facts.</summary>
    public string Framework { get; set; } = "net10.0";

    /// <summary>The imported files of the facts.</summary>
    public IReadOnlyList<string> ImportedFiles { get; set; } = [];

    /// <inheritdoc />
    public Task<ProjectFacts> ReadAsync(string projectPath, CancellationToken cancellation)
    {
        reads.Add(projectPath);
        return error is null
            ? Task.FromResult(new ProjectFacts(Framework, "11.3.22") { ImportedFiles = ImportedFiles })
            : Task.FromException<ProjectFacts>(new PreviewSetupException($"{error} {projectPath}"));
    }
}
