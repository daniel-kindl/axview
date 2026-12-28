using AxView.Building;

namespace AxView.Picker;

/// <summary>Shows each build in the <see cref="LauncherWindow"/>. Call it on the UI thread.</summary>
/// <param name="getWindow">Gives the window. The first build calls it.</param>
internal sealed class LauncherDisplay(Func<LauncherWindow> getWindow) : IBuildDisplay
{
    private LauncherWindow? window;

    /// <summary>Shows each build in a window that is already open.</summary>
    /// <param name="window">The window.</param>
    public LauncherDisplay(LauncherWindow window)
        : this(() => window)
    {
        this.window = window;
    }

    /// <inheritdoc />
    public CancellationToken Closed => window?.ClosedByUser ?? CancellationToken.None;

    /// <inheritdoc />
    public IBuildProgress Show(string appName)
    {
        window ??= getWindow();
        return window.ShowBuild(appName);
    }

    /// <inheritdoc />
    public void CloseWindow() => window?.Hide();
}
