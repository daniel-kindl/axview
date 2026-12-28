using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;

using Avalonia.Threading;

using AxView.Protocol;

namespace AxView.Host.Startup;

/// <summary>Connects the host to the pipe of the launcher.</summary>
/// <param name="channel">The channel. It stays open until the host exits.</param>
internal sealed class LauncherLink(HostChannel channel) : ILauncherLink
{
    // The launcher makes the pipe before it starts the host.
    private static readonly TimeSpan connectTimeout = TimeSpan.FromSeconds(2);

    /// <summary>Connects to the launcher.</summary>
    /// <param name="name">The name of the pipe, or null.</param>
    /// <returns>The link, or null without a pipe. The host then exits for each rebuild and each project switch.</returns>
    [SuppressMessage("Reliability", "CA2000", Justification = "The link owns the pipe and the channel until the host exits.")]
    public static LauncherLink? Connect(string? name)
    {
        if (name is null)
        {
            return null;
        }

        NamedPipeClientStream pipe = HostChannel.CreateClient(name);
        try
        {
            pipe.Connect((int)connectTimeout.TotalMilliseconds);
            return new LauncherLink(new HostChannel(pipe));
        }
        catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"axview: no connection to the launcher: {ex.Message}");
            pipe.Dispose();
            return null;
        }
    }

    /// <inheritdoc />
    public void Send(HostMessage message) => channel.Send(message);

    /// <inheritdoc />
    public void Start(Action<HostMessage?> receive) => _ = Task.Run(async () =>
    {
        HostMessage? message;
        do
        {
            message = await channel.ReadAsync();
            HostMessage? received = message;
            Dispatcher.UIThread.Post(() => receive(received));
        }
        while (message is not null);
    });
}
