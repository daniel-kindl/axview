using System.IO.Pipes;
using System.Text.Json;

namespace AxView.Protocol;

/// <summary>Sends messages between the launcher and one preview host, over a named pipe of the user.</summary>
/// <remarks>
/// Each message is one line of JSON, for example <c>{"Kind":4,"Text":"Tasker"}</c>.
/// The app code in the host can use the standard streams. Thus the messages do not go there.
/// </remarks>
/// <param name="pipe">The pipe. The channel owns it. It must have a connection before the first message.</param>
internal sealed class HostChannel(PipeStream pipe) : IDisposable
{
    // The path of a pipe has a limit of about 100 characters on macOS, and the temporary folder uses half of it.
    private const int NameLength = 12;

    private readonly StreamReader reader = new(pipe);

    // Two threads can send at the same time. Each message must stay one line.
    private readonly TextWriter writer = TextWriter.Synchronized(new StreamWriter(pipe));

    /// <summary>Makes a name for a new pipe.</summary>
    public static string CreateName() => $"axview-{Guid.NewGuid().ToString("N")[..NameLength]}";

    /// <summary>Creates the pipe of the launcher.</summary>
    /// <param name="name">The name of the pipe.</param>
    public static NamedPipeServerStream CreateServer(string name) =>
        new(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

    /// <summary>Creates the pipe of a host.</summary>
    /// <param name="name">The name that the launcher gave.</param>
    public static NamedPipeClientStream CreateClient(string name) =>
        new(".", name, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

    /// <summary>Waits for the next message.</summary>
    /// <returns>The message, or null when the other process closed the pipe.</returns>
    public async Task<HostMessage?> ReadAsync()
    {
        try
        {
            string? line = await reader.ReadLineAsync();
            return line is null ? null : JsonSerializer.Deserialize<HostMessage>(line);
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            return null;
        }
    }

    /// <summary>Sends a message. Does nothing when the other process closed the pipe. Any thread can call it.</summary>
    /// <param name="message">The message.</param>
    public void Send(HostMessage message)
    {
        try
        {
            writer.WriteLine(JsonSerializer.Serialize(message));
            writer.Flush();
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // The other process is gone. The reader of this process gets the end of the pipe.
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        // The pipe goes first. Else the writer would wait for a process that does not read.
        pipe.Dispose();
        reader.Dispose();
        try
        {
            writer.Dispose();
        }
        catch (ObjectDisposedException)
        {
            // The writer cannot send its last characters to a closed pipe. Each message was sent already.
        }
    }
}
