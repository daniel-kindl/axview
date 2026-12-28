using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO.Pipes;

using AxView.Building;
using AxView.Protocol;
using AxView.Resolution;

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
    private readonly CancellationTokenSource processStop = new();
    private readonly CancellationTokenSource closed = new();
    private readonly NamedPipeServerStream pipe;
    private readonly HostChannel channel;

    /// <summary>Starts a host.</summary>
    /// <param name="start">Starts the host with the name of the pipe. The token stops the process. The task ends with the exit code of the host.</param>
    public RunningHost(Func<string, CancellationToken, Task<int>> start)
    {
        string name = HostChannel.CreateName();
        pipe = HostChannel.CreateServer(name);
        channel = new HostChannel(pipe);
        Exit = RunAsync(start(name, processStop.Token));
        _ = ReadAsync();
    }

    /// <summary>Gets the task of the host. It ends with the exit code when the host is gone.</summary>
    public Task<int> Exit { get; }

    /// <summary>Gets the task that ends when the window shows.</summary>
    public Task Shown => shown.Task;

    /// <summary>Gets the task that ends with the exit reason when the host wrote a <see cref="HandOff"/> and keeps its window open.</summary>
    public Task<int> HandedOff => handedOff.Task;

    /// <summary>Gets a value that tells if the user works in another window. <see cref="PrepareAsync"/> gets it from the host.</summary>
    public bool IsInactive { get; private set; }

    /// <summary>Gets the token that ends the work for the next host, because this host is gone.</summary>
    public CancellationToken Closed => closed.Token;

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

    /// <summary>Closes the window of the host and waits for the end of the process.</summary>
    /// <param name="limit">The longest time that the host gets. Then the launcher stops the process.</param>
    public async Task CloseAsync(TimeSpan limit)
    {
        // A host that hangs does not read. The pipe can be full then, and must not stop the launcher.
        _ = Task.Run(() => channel.Send(new HostMessage(HostMessageKind.Close)));
        if (await Task.WhenAny(Exit, Task.Delay(limit)) != Exit)
        {
            await processStop.CancelAsync();
        }

        try
        {
            _ = await Exit;
        }
        catch (Exception ex) when (ex is OperationCanceledException or PreviewSetupException)
        {
            // The launcher stopped the process. The next window does not need its result.
        }
    }

    private async Task<int> RunAsync(Task<int> host)
    {
        try
        {
            return await host;
        }
        finally
        {
            // The user closed the window, or the host failed. A build for it has no use.
            await closed.CancelAsync();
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
                case HostMessageKind.Inactive:
                    IsInactive = true;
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
