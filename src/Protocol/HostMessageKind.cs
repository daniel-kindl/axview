namespace AxView.Protocol;

/// <summary>The meaning of a <see cref="HostMessage"/>.</summary>
internal enum HostMessageKind
{
    /// <summary>Host to launcher: the window shows. The launcher can close the window of the previous host.</summary>
    Shown,

    /// <summary>
    /// Host to launcher: the host wrote a <see cref="HandOff"/> and keeps its window open. The text is the number of the <see cref="ExitReason"/>.
    /// </summary>
    HandOff,

    /// <summary>Host to launcher: the user stops the build.</summary>
    CancelBuild,

    /// <summary>Host to launcher: the user works in another window. It comes before <see cref="Ready"/>. The next window must not take the focus.</summary>
    Inactive,

    /// <summary>Host to launcher: the settings are saved. The text is the full path of the shown file, or empty for the control gallery.</summary>
    Ready,

    /// <summary>Launcher to host: a build of the app runs.</summary>
    BuildStarted,

    /// <summary>Launcher to host: the next host starts now. The host saves its settings and answers with <see cref="Ready"/>.</summary>
    Prepare,

    /// <summary>Launcher to host: the window of the next host shows. The host exits.</summary>
    Close,
}
