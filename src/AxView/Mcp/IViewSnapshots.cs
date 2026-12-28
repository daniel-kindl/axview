using AxView.Protocol;

namespace AxView.Mcp;

/// <summary>Takes snapshots of views for an agent.</summary>
internal interface IViewSnapshots
{
    /// <summary>Takes one snapshot.</summary>
    /// <param name="axamlPath">The AXAML file.</param>
    /// <param name="request">The look of the snapshot. The method sets the paths of the files.</param>
    /// <param name="hasTree">True to get the visual tree.</param>
    /// <param name="cancellation">Stops the build and the host.</param>
    /// <returns>The result. A failed run is also a result.</returns>
    Task<ViewSnapshot> TakeAsync(string axamlPath, SnapshotRequest request, bool hasTree, CancellationToken cancellation);
}
