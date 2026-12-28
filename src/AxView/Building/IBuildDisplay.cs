namespace AxView.Building;

/// <summary>Shows the progress of each build of the app.</summary>
internal interface IBuildDisplay
{
    /// <summary>Gets the token that the user cancels when they close the window before the first preview shows. The session then ends.</summary>
    CancellationToken Closed => CancellationToken.None;

    /// <summary>Shows that a build of the app starts.</summary>
    /// <param name="appName">The assembly name of the app.</param>
    /// <returns>The progress of the build. Dispose it when the build stops.</returns>
    IBuildProgress Show(string appName);

    /// <summary>Closes the window of the last build, because the preview shows. A display without such a window does nothing.</summary>
    void CloseWindow()
    {
    }
}
