using System.ComponentModel;

using AxView.Protocol;

using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace AxView.Mcp;

/// <summary>The tools of the MCP server.</summary>
/// <remarks>The names, the parameters, and the results are a public API. Agents and their instructions use them.</remarks>
/// <param name="snapshots">Takes the snapshots.</param>
internal sealed class ViewTools(IViewSnapshots snapshots)
{
    /// <summary>The name of the tool that gives a picture of a view.</summary>
    public const string RenderName = "render_view";

    /// <summary>The name of the tool that gives the visual tree of a view.</summary>
    public const string TreeName = "get_visual_tree";

    private const string PngType = "image/png";
    private const string FileHelp = "The .axaml file of the view. Use an absolute path.";
    private const string SizeHelp = "Fit, Phone, Tablet, Desktop, or a width and a height such as 500x300. The default is 1280x800.";
    private const string ThemeHelp = "Default, Light, or Dark. Default is the theme of the app.";
    private const string CultureHelp = "The culture of the app, for example cs or en-US.";
    private const string ViewModelHelp = "The full type name of the ViewModel for the DataContext. Without it, the view uses its design-time DataContext.";
    private const string ElementHelp = "The x:Name or the text of one element, for example a button. Use it with state.";
    private const string StateHelp = "The state of that element: PointerOver, Pressed, Focused, Disabled, or Error. Use it with element.";

    /// <summary>Makes the tools.</summary>
    /// <remarks>The tools give no hint that they are safe, because they build the app and run its code.</remarks>
    public McpServerPrimitiveCollection<McpServerTool> Create() =>
    [
        McpServerTool.Create(RenderAsync, new McpServerToolCreateOptions
        {
            Name = RenderName,
            Title = "Render an Avalonia view",
            Description =
                "Renders one Avalonia AXAML file as the app shows it. Gives a PNG and a JSON report with the load error and its line, " +
                "the binding errors, and layout problems such as cut text, overlaps and low contrast. " +
                "Builds the app first when it has no build or its code changed. A change of the AXAML file needs no build.",
        }),
        McpServerTool.Create(GetVisualTreeAsync, new McpServerToolCreateOptions
        {
            Name = TreeName,
            Title = "Get the visual tree of an Avalonia view",
            Description =
                "Renders one Avalonia AXAML file and gives its visual tree as JSON: the type, name, classes, bounds, text and DataContext type " +
                "of each element. The tree of a large view is long. Use render_view to look at the view.",
        }),
    ];

    /// <summary>Gives the picture and the report of a view.</summary>
    public async Task<CallToolResult> RenderAsync(
        [Description(FileHelp)] string file,
        [Description(SizeHelp)] string? size = null,
        [Description(ThemeHelp)] string? theme = null,
        [Description(CultureHelp)] string? culture = null,
        [Description(ViewModelHelp)] string? viewModel = null,
        [Description(ElementHelp)] string? element = null,
        [Description(StateHelp)] string? state = null,
        [Description("True to crop the picture to the content of the view.")] bool fitContent = false,
        CancellationToken cancellation = default)
    {
        SnapshotRequest request = CreateRequest(file, size, theme, culture, viewModel, element, state) with { ChecksLayout = true, FitsContent = fitContent };
        ViewSnapshot snapshot = await snapshots.TakeAsync(file, request, hasTree: false, cancellation);
        List<ContentBlock> content = [];
        if (snapshot.Png is byte[] png)
        {
            content.Add(ImageContentBlock.FromBytes(png, PngType));
        }

        content.AddRange(TextsOf(snapshot.Error, snapshot.Report));
        return new CallToolResult { Content = content, IsError = snapshot.Error is not null };
    }

    /// <summary>Gives the visual tree of a view.</summary>
    public async Task<CallToolResult> GetVisualTreeAsync(
        [Description(FileHelp)] string file,
        [Description(SizeHelp)] string? size = null,
        [Description(ThemeHelp)] string? theme = null,
        [Description(CultureHelp)] string? culture = null,
        [Description(ViewModelHelp)] string? viewModel = null,
        [Description(ElementHelp)] string? element = null,
        [Description(StateHelp)] string? state = null,
        CancellationToken cancellation = default)
    {
        SnapshotRequest request = CreateRequest(file, size, theme, culture, viewModel, element, state);
        ViewSnapshot snapshot = await snapshots.TakeAsync(file, request, hasTree: true, cancellation);
        return snapshot.Error is null
            ? new CallToolResult { Content = [.. TextsOf(snapshot.Tree)] }
            : new CallToolResult { Content = [.. TextsOf(snapshot.Error, snapshot.Report)], IsError = true };
    }

    private static IEnumerable<ContentBlock> TextsOf(params string?[] texts) =>
        texts.OfType<string>().Select(text => new TextContentBlock { Text = text });

    private static SnapshotRequest CreateRequest(
        string file, string? size, string? theme, string? culture, string? viewModel, string? element, string? state)
    {
        if (string.IsNullOrWhiteSpace(file))
        {
            throw new McpException("The parameter file is empty.");
        }

        if ((element is null) != (state is null))
        {
            throw new McpException("Use element and state together.");
        }

        try
        {
            return new SnapshotRequest(
                ViewModelName: viewModel,
                Size: size is null ? null : PreviewSize.Parse(size),
                Theme: theme is null ? null : HostOptions.ParseTheme(theme),
                Culture: culture is null ? null : HostOptions.ParseCulture(culture),
                State: state is null ? null : StateRequest.Create(state, element!));
        }
        catch (ArgumentException ex)
        {
            // The agent gets the text of only this exception type.
            throw new McpException(ex.Message, ex);
        }
    }
}
