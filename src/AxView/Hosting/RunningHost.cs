using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO.Pipes;

using AxView.Building;
using AxView.Protocol;

namespace AxView.Hosting;

/// <summary>A preview host with an open window, and its messages.</summary>
[SuppressMessage("Design", "CA1001", Justification = "The channel lives until the host exits. The end of the host disposes it.")]
internal sealed class RunningHost
{
    // A host that hangs in app code does not answer. The next host then starts with the last saved settings.
    private static readonly TimeSpan answerLimit = TimeSpan.FromSeconds(2);

    private readonly TaskCompletionSource shown = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<int> handedOff = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<string> ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly CancellationTokenSource buildCancellation = new();
    private readonly NamedPipeServerStream pipe;
    private readonly HostChannel channel;

    /// <summary>Starts a host.</summary>
    /// <param name="start">Starts the host with the name of the pipe. The task ends with the exit code of the host.</param>
    public RunningHost(Func<string, Task<int>> start)
    {
        string name = HostChannel.CreateName();
        pipe = HostChannel.CreateServer(name);
        channel = new HostChannel(pipe);
        Exit = RunAsync(start(name));
        _ = ReadAsync();
    }

    /// <summary>Gets the task of the host. It ends with the exit code when the host is gone.</summary>
    public Task<int> Exit { get; }

    /// <summary>Gets the task that ends when the window shows.</summary>
    public Task Shown => shown.Task;

    /// <summary>Gets the task that ends with the exit reason when the host wrote a <see cref="HandOff"/> and keeps its window open.</summary>
    public Task<int> HandedOff => handedOff.Task;

    /// <summary>Shows a build in the window of the host.</summary>
    /// <returns>The progress. The user cancels the build with a button, or closes the window.</returns>
    public IBuildProgress ShowBuild()
    {
        channel.Send(new HostMessage(HostMessageKind.BuildStarted));
        return new Progress(buildCancellation.Token);
    }

    /// <summary>Tells the host to save its settings, because the next host reads them.</summary>
    /// <returns>The file that the host shows, or null when the host shows none or does not answer.</returns>
    public async Task<string?> PrepareAsync()
    {
        channel.Send(new HostMessage(HostMessageKind.Prepare));
        if (await Task.WhenAny(ready.Task, Exit, Task.Delay(answerLimit)) != ready.Task)
        {
            return null;
        }

        string file = await ready.Task;
        return file.Length > 0 ? file : null;
    }

    /// <summary>Closes the window of the host.</summary>
    public void Close() => channel.Send(new HostMessage(HostMessageKind.Close));

    private async Task<int> RunAsync(Task<int> host)
    {
        try
        {
            return await host;
        }
        finally
        {
            // The user closed the window, or the host failed. A build for it has no use.
            await buildCancellation.CancelAsync();
            channel.Dispose();
        }
    }

    private async Task ReadAsync()
    {
        try
        {
            await pipe.WaitForConnectionAsync();
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            // The host ended before it connected.
            return;
        }

        while (await channel.ReadAsync() is HostMessage message)
        {
            switch (message.Kind)
            {
                case HostMessageKind.Shown:
                    _ = shown.TrySetResult();
                    break;
                case HostMessageKind.HandOff:
                    _ = handedOff.TrySetResult(int.Parse(message.Text, CultureInfo.InvariantCulture));
                    break;
                case HostMessageKind.Ready:
                    _ = ready.TrySetResult(message.Text);
                    break;
                case HostMessageKind.CancelBuild:
                    await buildCancellation.CancelAsync();
                    break;
                default:
                    break;
            }
        }
    }

    private sealed class Progress(CancellationToken cancellation) : IBuildProgress
    {
        /// <inheritdoc />
        public CancellationToken Cancellation => cancellation;

        /// <inheritdoc />
        /// <remarks>The window shows only that a build runs.</remarks>
        public void Report(string value)
        {
        }

        /// <inheritdoc />
        /// <remarks>The window stays until the window of the next host shows.</remarks>
        public void Dispose()
        {
        }
    }
}
