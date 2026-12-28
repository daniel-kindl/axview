extern alias host;

using host::AxView.Host.Startup;
using host::AxView.Protocol;

namespace AxView.Tests.Host;

/// <summary>A launcher that keeps the messages of the host. The test sends the messages of the launcher.</summary>
internal sealed class FakeLauncherLink : ILauncherLink
{
    private readonly List<HostMessage> sent = [];
    private Action<HostMessage?>? receive;

    /// <summary>The messages of the host, in order.</summary>
    public IReadOnlyList<HostMessage> Sent => sent;

    /// <inheritdoc />
    public void Send(HostMessage message) => sent.Add(message);

    /// <inheritdoc />
    public void Start(Action<HostMessage?> receive) => this.receive = receive;

    /// <summary>Gives a message to the host.</summary>
    /// <param name="message">The message, or null for the end of the launcher.</param>
    public void Receive(HostMessage? message) => receive!(message);
}
