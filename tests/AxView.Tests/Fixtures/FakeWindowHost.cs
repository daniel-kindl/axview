using System.Globalization;
using System.IO.Pipes;

using AxView.Protocol;

namespace AxView.Tests.Fixtures;

/// <summary>One host of <see cref="FakeWindowHosts"/>.</summary>
/// <param name="options">The options that the launcher gave.</param>
/// <param name="stop">The token that stops the process.</param>
internal sealed class FakeWindowHost(HostOptions options, CancellationToken stop) : IDisposable
{
    /// <summary>The longest time that a test waits.</summary>
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    private NamedPipeClientStream? pipe;
    private HostChannel? channel;

    /// <summary>The options that the launcher gave.</summary>
    public HostOptions Options { get; } = options;

    /// <summary>The token that stops the process.</summary>
    public CancellationToken Stop { get; } = stop;

    /// <summary>The end of the host. The test sets the exit code.</summary>
    public TaskCompletionSource<int> Exit { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Connects to the pipe of the launcher.</summary>
    public async Task ConnectAsync()
    {
        pipe = HostChannel.CreateClient(Options.ChannelName!);
        channel = new HostChannel(pipe);
        await pipe.ConnectAsync((int)Limit.TotalMilliseconds);
    }

    /// <summary>Sends a message to the launcher.</summary>
    public void Send(HostMessageKind kind, string text = "") => channel!.Send(new HostMessage(kind, text));

    /// <summary>Hands off, and keeps the window open.</summary>
    public void HandOff(ExitReason reason) => Send(HostMessageKind.HandOff, ((int)reason).ToString(CultureInfo.InvariantCulture));

    /// <summary>Waits for the next message of the launcher.</summary>
    public async Task<HostMessage?> ReadAsync() => await channel!.ReadAsync().WaitAsync(Limit);

    /// <inheritdoc />
    public void Dispose()
    {
        channel?.Dispose();
        pipe?.Dispose();
    }
}
