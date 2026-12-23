using AxView.Building;
using AxView.Resolution;

namespace AxView.Tests.Fixtures;

/// <summary>An output builder that records each build. It builds nothing.</summary>
/// <param name="error">If set, each build fails with this message.</param>
/// <param name="built">If set, called with the output of each build. It can write the files of the output.</param>
internal sealed class FakeOutputBuilder(string? error = null, Action<AppOutput>? built = null) : IOutputBuilder
{
    /// <summary>The line that each build reports.</summary>
    public const string BuildLine = "Ui -> Ui.dll";

    private readonly List<(AppOutput Output, CancellationToken Cancellation)> builds = [];

    /// <summary>The app outputs that callers built, in order.</summary>
    public IReadOnlyList<AppOutput> Builds => [.. builds.Select(build => build.Output)];

    /// <summary>The cancellation token of each build, in order.</summary>
    public IReadOnlyList<CancellationToken> Cancellations => [.. builds.Select(build => build.Cancellation)];

    /// <inheritdoc />
    public Task BuildAsync(AppOutput output, IProgress<string> progress, CancellationToken cancellation)
    {
        builds.Add((output, cancellation));
        progress.Report(BuildLine);
        built?.Invoke(output);
        return error is null ? Task.CompletedTask : Task.FromException(new PreviewSetupException(error));
    }
}
