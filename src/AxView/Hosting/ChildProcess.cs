using System.Diagnostics;

using AxView.Resolution;

namespace AxView.Hosting;

/// <summary>Runs a process until it ends, its time is over, or the caller stops it.</summary>
internal static class ChildProcess
{
    // A program that the process started can keep the streams open after the end of the process.
    private static readonly TimeSpan outputLimit = TimeSpan.FromSeconds(5);

    /// <summary>Runs a process.</summary>
    /// <param name="info">The start information. The method sets the redirection of the streams.</param>
    /// <param name="outputReceived">
    /// Gets each line of both output streams, on worker threads. The process then has no standard input.
    /// Null gives the process the console of this process.
    /// </param>
    /// <param name="timeout">The longest time that the process can run.</param>
    /// <param name="cancellation">Stops the process and its child processes.</param>
    /// <returns>The exit code.</returns>
    /// <exception cref="PreviewSetupException">The process cannot start, or its time is over. The process does not run any more.</exception>
    /// <exception cref="OperationCanceledException">The caller stopped the process. The process does not run any more.</exception>
    public static async Task<int> RunAsync(
        ProcessStartInfo info, Action<string>? outputReceived, TimeSpan timeout, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        bool isRedirected = outputReceived is not null;
        info.RedirectStandardInput = isRedirected;
        info.RedirectStandardOutput = isRedirected;
        info.RedirectStandardError = isRedirected;
        using Process process = Process.Start(info) ?? throw new PreviewSetupException($"Cannot start '{info.FileName}'.");
        if (outputReceived is not null)
        {
            // The last call gives null.
            void Receive(object sender, DataReceivedEventArgs e)
            {
                if (e.Data is string line)
                {
                    outputReceived(line);
                }
            }

            process.StandardInput.Close();
            process.OutputDataReceived += Receive;
            process.ErrorDataReceived += Receive;
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }

        TaskCompletionSource exited = new(TaskCreationOptions.RunContinuationsAsynchronously);
        process.Exited += (_, _) => exited.TrySetResult();
        process.EnableRaisingEvents = true;
        using CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        stop.CancelAfter(timeout);
        try
        {
            await exited.Task.WaitAsync(stop.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            await exited.Task;
            await ReadRemainingOutputAsync(process);
            cancellation.ThrowIfCancellationRequested();
            throw new PreviewSetupException($"The preview host did not end in {timeout.TotalSeconds:0} seconds. The view can have an endless loop.");
        }

        await ReadRemainingOutputAsync(process);
        return process.ExitCode;
    }

    private static async Task ReadRemainingOutputAsync(Process process)
    {
        using CancellationTokenSource stop = new(outputLimit);
        try
        {
            // The process does not run any more. This call waits for the end of its streams.
            await process.WaitForExitAsync(stop.Token);
        }
        catch (OperationCanceledException)
        {
            // Another program holds the streams. The lines of the process are here.
        }
    }
}
