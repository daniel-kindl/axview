namespace AxView.Building;

/// <summary>Shows each build of a session that does not run on the UI thread. The first build starts the UI.</summary>
/// <param name="ui">The UI of the session.</param>
/// <param name="display">The display that needs the UI thread.</param>
internal sealed class OnDemandBuildDisplay(OnDemandUi ui, IBuildDisplay display) : IBuildDisplay
{
    /// <inheritdoc />
    public IBuildProgress Show(string appName) => new Progress(ui, ui.Invoke(() => display.Show(appName)));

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
