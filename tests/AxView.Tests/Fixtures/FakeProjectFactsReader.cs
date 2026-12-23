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

    /// <inheritdoc />
    public Task<ProjectFacts> ReadAsync(string projectPath)
    {
        reads.Add(projectPath);
        return error is null
            ? Task.FromResult(new ProjectFacts("net10.0", "11.3.22"))
            : Task.FromException<ProjectFacts>(new PreviewSetupException($"{error} {projectPath}"));
    }
}
