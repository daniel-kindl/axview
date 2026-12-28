using AxView.Protocol;

namespace AxView.Host.Startup;

/// <summary>The connection of the preview window to the launcher.</summary>
internal interface ILauncherLink
{
    /// <summary>Sends a message to the launcher.</summary>
    /// <param name="message">The message.</param>
    void Send(HostMessage message);

    /// <summary>Starts to receive the messages of the launcher.</summary>
    /// <param name="receive">Gets each message on the UI thread. Null tells that the launcher is gone.</param>
    void Start(Action<HostMessage?> receive);
}
