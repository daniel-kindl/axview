using AxView.Mcp;
using AxView.Protocol;

namespace AxView.Tests.Fixtures;

/// <summary>Gives a scripted snapshot, and keeps the last request.</summary>
/// <param name="result">The result of each snapshot.</param>
internal sealed class FakeViewSnapshots(ViewSnapshot result) : IViewSnapshots
{
    /// <summary>The file of the last call, or null before it.</summary>
    public string? File { get; private set; }

    /// <summary>The request of the last call, or null before it.</summary>
    public SnapshotRequest? Request { get; private set; }

    /// <summary>True when the last call asked for the visual tree.</summary>
    public bool HasTree { get; private set; }

    /// <inheritdoc />
    public Task<ViewSnapshot> TakeAsync(string axamlPath, SnapshotRequest request, bool hasTree, CancellationToken cancellation)
    {
        File = axamlPath;
        Request = request;
        HasTree = hasTree;
        return Task.FromResult(result);
    }
}
