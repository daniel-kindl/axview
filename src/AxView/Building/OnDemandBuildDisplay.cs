namespace AxView.Building;

/// <summary>Shows each build of a session that does not run on the UI thread. The first build starts the UI.</summary>
/// <param name="ui">The UI of the session.</param>
/// <param name="display">The display that needs the UI thread.</param>
internal sealed class OnDemandBuildDisplay(OnDemandUi ui, IBuildDisplay display) : IBuildDisplay
{
    private bool isShown;

    /// <inheritdoc />
    public CancellationToken Closed => display.Closed;

    /// <inheritdoc />
    public IBuildProgress Show(string appName)
    {
        isShown = true;
        return new Progress(ui, ui.Invoke(() => display.Show(appName)));
    }

    /// <inheritdoc />
    public void CloseWindow()
    {
        // Without a build, the UI does not run.
        if (isShown)
        {
            _ = ui.Invoke(() =>
            {
                display.CloseWindow();
                return true;
            });
        }
    }

    private sealed class Progress(OnDemandUi ui, IBuildProgress progress) : IBuildProgress
    {
        /// <inheritdoc />
        public CancellationToken Cancellation { get; } = progress.Cancellation;

        /// <inheritdoc />
        public void Report(string value) => progress.Report(value);

        /// <inheritdoc />
        public void Dispose() =>
            _ = ui.Invoke(() =>
            {
                progress.Dispose();
                return true;
            });
    }
}
