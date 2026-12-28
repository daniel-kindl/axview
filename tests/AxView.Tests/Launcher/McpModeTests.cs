using System.IO.Pipelines;

using AxView.Mcp;
using AxView.Protocol;
using AxView.Tests.Fixtures;

using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace AxView.Tests.Launcher;

/// <summary>Talks to the server as an agent does: with a real client and the real protocol, without a process.</summary>
public sealed class McpModeTests
{
    private const string File = "/src/Ui/Views/Main.axaml";
    private static readonly byte[] png = [1, 2, 3];

    [Fact]
    public async Task ListTools_GivesTheToolsAndTheirParametersAsync()
    {
        IList<McpClientTool> tools = await AskAsync(
            new FakeViewSnapshots(new ViewSnapshot(png, "{}", null, null)),
            async client => await client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken));

        string[] common = ["file", "size", "theme", "culture", "viewModel", "element", "state"];
        Assert.Equal(["get_visual_tree", "render_view"], tools.Select(tool => tool.Name).Order(StringComparer.Ordinal));
        Assert.Equal([.. common, "fitContent"], ParametersOf(tools.Single(tool => tool.Name == "render_view")));
        Assert.Equal(common, ParametersOf(tools.Single(tool => tool.Name == "get_visual_tree")));
        Assert.All(tools, tool => Assert.Equal(["file"], tool.JsonSchema.GetProperty("required").EnumerateArray().Select(name => name.GetString())));
    }

    [Fact]
    public async Task RenderView_GivesThePictureAndTheReportAsync()
    {
        FakeViewSnapshots snapshots = new(new ViewSnapshot(png, "{\"ExitReason\":\"Ok\"}", null, null));

        CallToolResult result = await CallAsync(snapshots, "render_view", new Dictionary<string, object?>
        {
            ["file"] = File,
            ["size"] = "500x300",
            ["theme"] = "dark",
            ["culture"] = "cs",
            ["viewModel"] = "Ui.MainViewModel",
            ["element"] = "btnSave",
            ["state"] = "pointerover",
            ["fitContent"] = true,
        });

        Assert.NotEqual(true, result.IsError);
        ImageContentBlock image = Assert.IsType<ImageContentBlock>(result.Content[0]);
        Assert.Equal("image/png", image.MimeType);
        Assert.Equal(png, image.DecodedData.ToArray());
        Assert.Equal("{\"ExitReason\":\"Ok\"}", Assert.IsType<TextContentBlock>(result.Content[1]).Text);
        Assert.Equal(File, snapshots.File);
        Assert.False(snapshots.HasTree);
        SnapshotRequest expected = new(
            ViewModelName: "Ui.MainViewModel",
            Size: new PreviewSize(PreviewSizePreset.Custom, 500, 300),
            Theme: PreviewTheme.Dark,
            FitsContent: true,
            ChecksLayout: true,
            Culture: "cs",
            State: new StateRequest(ElementState.PointerOver, "btnSave"));
        Assert.Equal(expected, snapshots.Request);
    }

    [Fact]
    public async Task GetVisualTree_GivesTheTreeAsync()
    {
        FakeViewSnapshots snapshots = new(new ViewSnapshot(png, "{}", "{\"Type\":\"Panel\"}", null));

        CallToolResult result = await CallAsync(snapshots, "get_visual_tree", new Dictionary<string, object?> { ["file"] = File });

        Assert.True(snapshots.HasTree);
        Assert.Equal("{\"Type\":\"Panel\"}", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
    }

    [Theory]
    [InlineData("render_view")]
    [InlineData("get_visual_tree")]
    public async Task Call_OfAViewThatDoesNotRender_GivesAnErrorWithTheReportAsync(string tool)
    {
        FakeViewSnapshots snapshots = new(new ViewSnapshot(null, "{\"Line\":2}", null, "The view did not render."));

        CallToolResult result = await CallAsync(snapshots, tool, new Dictionary<string, object?> { ["file"] = File });

        Assert.True(result.IsError);
        Assert.Equal(["The view did not render.", "{\"Line\":2}"], result.Content.Select(block => Assert.IsType<TextContentBlock>(block).Text));
    }

    [Theory]
    [InlineData("size", "Huge", "Huge")]
    [InlineData("theme", "Blue", "Blue")]
    [InlineData("culture", "no-such-culture", "no-such-culture")]
    [InlineData("state", "Pressed", "element and state")]
    [InlineData("file", " ", "file")]
    [InlineData("element", "btnSave", "element and state")]
    public async Task Call_WithABadValue_TellsTheProblemAndTakesNoSnapshotAsync(string parameter, string value, string message)
    {
        FakeViewSnapshots snapshots = new(new ViewSnapshot(png, "{}", null, null));

        CallToolResult result = await CallAsync(snapshots, "render_view", new Dictionary<string, object?> { ["file"] = File, [parameter] = value });

        Assert.True(result.IsError);
        Assert.Contains(message, Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text, StringComparison.Ordinal);
        Assert.Null(snapshots.Request);
    }

    private static IEnumerable<string> ParametersOf(McpClientTool tool) =>
        tool.JsonSchema.GetProperty("properties").EnumerateObject().Select(property => property.Name);

    // The tools build the app and run its code. A client can use a wrong hint to skip its question to the user.
    [Fact]
    public void CreateOptions_ToolsDoNotClaimToBeSafe() =>
        Assert.All(
            McpMode.CreateOptions(new FakeViewSnapshots(new ViewSnapshot(png, null, null, null))).ToolCollection!,
            tool =>
            {
                Assert.NotEqual(false, tool.ProtocolTool.Annotations?.DestructiveHint);
                Assert.NotEqual(false, tool.ProtocolTool.Annotations?.OpenWorldHint);
                Assert.NotEqual(true, tool.ProtocolTool.Annotations?.ReadOnlyHint);
            });

    private static Task<CallToolResult> CallAsync(IViewSnapshots snapshots, string tool, IReadOnlyDictionary<string, object?> arguments) =>
        AskAsync(snapshots, async client => await client.CallToolAsync(tool, arguments, cancellationToken: TestContext.Current.CancellationToken));

    private static async Task<TResult> AskAsync<TResult>(IViewSnapshots snapshots, Func<McpClient, Task<TResult>> ask)
    {
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        Pipe toServer = new();
        Pipe toClient = new();
        McpServerOptions options = McpMode.CreateOptions(snapshots);
        await using StreamServerTransport transport = new(toServer.Reader.AsStream(), toClient.Writer.AsStream(), "axview");
        await using McpServer server = McpServer.Create(transport, options);
        Task run = server.RunAsync(cancellation);
        TResult result;
        await using (McpClient client = await McpClient.CreateAsync(
            new StreamClientTransport(toServer.Writer.AsStream(), toClient.Reader.AsStream()), cancellationToken: cancellation))
        {
            result = await ask(client);
        }

        await toServer.Writer.CompleteAsync();
        await run;
        return result;
    }
}
