namespace AxView.Building;

/// <summary>Shows no build. The snapshot modes use it, because they have no UI.</summary>
/// <param name="cancellation">Stops each build.</param>
internal sealed class QuietBuildDisplay(CancellationToken cancellation = default) : IBuildDisplay, IBuildProgress
{
    /// <inheritdoc />
    public CancellationToken Cancellation => cancellation;

    /// <inheritdoc />
    public IBuildProgress Show(string appName) => this;

    /// <inheritdoc />
    public void Report(string value)
    {
    }

    /// <inheritdoc />
    public void Dispose()
    {
    }
}
