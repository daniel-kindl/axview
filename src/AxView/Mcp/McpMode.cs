using System.Runtime.InteropServices;

using AxView.Chrome;
using AxView.Protocol;

using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace AxView.Mcp;

/// <summary>Runs AxView as an MCP server on the standard input and output, for agents such as Claude Code.</summary>
/// <remarks>
/// Only the protocol can write to the standard output. All other text goes to the standard error stream.
/// The server ends when the client closes the standard input. It then stops its build and its host.
/// </remarks>
internal static class McpMode
{
    /// <summary>Serves the client until it closes the connection.</summary>
    /// <returns>The exit code.</returns>
    public static int Run()
    {
        using CancellationTokenSource stop = new();
        using PosixSignalRegistration terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
        {
            context.Cancel = true;
            stop.Cancel();
        });
        RunAsync(stop.Token).GetAwaiter().GetResult();
        return (int)ExitReason.Ok;
    }

    private static async Task RunAsync(CancellationToken stop)
    {
        using ViewSnapshots snapshots = ViewSnapshots.CreateDefault();
        McpServerOptions options = CreateOptions(snapshots);
        await using StdioServerTransport transport = new(options);
        await using McpServer server = McpServer.Create(transport, options);
        try
        {
            await server.RunAsync(stop);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // The user stopped the server.
        }
    }

    /// <summary>Makes the options of the server with its tools.</summary>
    /// <param name="snapshots">Takes the snapshots.</param>
    public static McpServerOptions CreateOptions(IViewSnapshots snapshots) =>
        new()
        {
            ServerInfo = new Implementation { Name = "axview", Version = AboutInfo.Read(typeof(McpMode).Assembly).Version },
            ToolCollection = new ViewTools(snapshots).Create(),
        };
}
