using AxView.Building;

namespace AxView.Picker;

/// <summary>Shows each build in the <see cref="LauncherWindow"/>. Call it on the UI thread.</summary>
/// <param name="getWindow">Gives the window. The first build calls it.</param>
internal sealed class LauncherDisplay(Func<LauncherWindow> getWindow) : IBuildDisplay
{
    private LauncherWindow? window;

    /// <inheritdoc />
    public IBuildProgress Show(string appName)
    {
        window ??= getWindow();
        return window.ShowBuild(appName);
    }

    /// <inheritdoc />
    public void CloseWindow() => window?.Hide();
}
