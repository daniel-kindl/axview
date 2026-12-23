using Avalonia.Threading;

namespace AxView.Building;

/// <summary>Runs a session, and starts the UI framework only when the session needs a window.</summary>
/// <remarks>
/// Most sessions show no build. The start of the UI framework would only delay the preview then.
/// The session runs on a worker thread. The thread that calls <see cref="Run"/> becomes the UI thread, because macOS needs the main thread.
/// </remarks>
/// <param name="startFramework">Starts the UI framework on the thread that calls it.</param>
internal sealed class OnDemandUi(Action startFramework) : IDisposable
{
    private readonly TaskCompletionSource requested = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly CancellationTokenSource stop = new();

    /// <summary>Runs the session to its end. Call it on the main thread.</summary>
    /// <param name="session">The session. It runs on a worker thread.</param>
    /// <returns>The exit code of the session.</returns>
    public int Run(Func<Task<int>> session)
    {
        Task<int> running = Task.Run(session);
        _ = Task.WaitAny(running, requested.Task);
        if (requested.Task.IsCompleted)
        {
            RunLoop(running);
        }

        return running.GetAwaiter().GetResult();
    }

    /// <summary>Starts the UI framework, if it does not run, and calls the function on the UI thread.</summary>
    /// <param name="function">The function that needs the UI thread.</param>
    /// <returns>The result of the function.</returns>
    public T Invoke<T>(Func<T> function)
    {
        _ = requested.TrySetResult();
        started.Task.GetAwaiter().GetResult();
        return Dispatcher.UIThread.Invoke(function);
    }

    /// <inheritdoc />
    public void Dispose() => stop.Dispose();

    private void RunLoop(Task running)
    {
        try
        {
            startFramework();
        }
        catch (Exception ex)
        {
            // The session waits for the UI. Without this, it would wait forever.
            started.SetException(ex);
            throw;
        }

        Task stopped = running.ContinueWith(_ => stop.Cancel(), TaskScheduler.Default);
        started.SetResult();
        Dispatcher.UIThread.MainLoop(stop.Token);
        stopped.GetAwaiter().GetResult();
    }
}
