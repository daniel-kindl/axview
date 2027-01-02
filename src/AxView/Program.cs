using Avalonia;

using AxView.Building;
using AxView.Hosting;
using AxView.Mcp;
using AxView.Picker;
using AxView.Protocol;
using AxView.Resolution;

namespace AxView;

/// <summary>Starts the launcher window, or previews a file given on the command line.</summary>
internal static class Program
{
    private const string McpOption = "--mcp";

    private const string Usage =
        "usage: axview [<file.axaml|folder> [--output <app-bin-dir>] [--snapshot <file.png> [--view-model <type>] [--tree <file.json>] [--report <file.json>] | --snapshot-all <dir>]" +
        " [--size <Fit|Phone|Tablet|Desktop|WxH>[,...]] [--theme <Default|Light|Dark>[,...]] [--culture <name>[,...]] [--fit-content] [--check] [--compare <saved.png|saved-dir>]]\n" +
        "       axview --mcp";

    [STAThread]
    public static int Main(string[] args)
    {
        if (args is [McpOption])
        {
            return McpMode.Run();
        }

        string? axaml = null;
        string? outputDir = null;
        string? snapshot = null;
        string? snapshotAll = null;
        string? viewModel = null;
        string? sizeText = null;
        string? themeText = null;
        string? cultureText = null;
        string? tree = null;
        string? report = null;
        string? compare = null;
        bool fitsContent = false;
        bool checksLayout = false;
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--output" when HasValue(args, i):
                    outputDir = args[++i];
                    break;
                case "--snapshot" when HasValue(args, i):
                    snapshot = Path.GetFullPath(args[++i]);
                    break;
                case "--snapshot-all" when HasValue(args, i):
                    snapshotAll = Path.GetFullPath(args[++i]);
                    break;
                case "--view-model" when HasValue(args, i):
                    viewModel = args[++i];
                    break;
                case "--size" when HasValue(args, i):
                    sizeText = args[++i];
                    break;
                case "--theme" when HasValue(args, i):
                    themeText = args[++i];
                    break;
                case "--culture" when HasValue(args, i):
                    cultureText = args[++i];
                    break;
                case "--tree" when HasValue(args, i):
                    tree = Path.GetFullPath(args[++i]);
                    break;
                case "--report" when HasValue(args, i):
                    report = Path.GetFullPath(args[++i]);
                    break;
                case "--compare" when HasValue(args, i):
                    compare = Path.GetFullPath(args[++i]);
                    break;
                case "--fit-content":
                    fitsContent = true;
                    break;
                case "--check":
                    checksLayout = true;
                    break;
                case McpOption:
                    return RejectArguments($"Use {McpOption} without other arguments.");
                case "-h" or "--help":
                    Console.WriteLine(Usage);
                    return 0;
                case string option when option.StartsWith('-'):
                    return RejectArguments($"'{option}' is not an option, or its value is missing.");
                case string file when axaml is not null:
                    return RejectArguments($"AxView opens one file. '{file}' is the second file.");
                default:
                    axaml = args[i];
                    break;
            }
        }

        SnapshotRequest request;
        try
        {
            IReadOnlyList<SnapshotVariant> variants = SnapshotVariant.Combine(sizeText, themeText, cultureText);
            SnapshotVariant? single = variants.Count == 1 ? variants[0] : null;
            string? list = single is null ? SnapshotVariant.ToArgument(variants) : null;
            request = new SnapshotRequest(
                snapshot, snapshotAll, viewModel, single?.Size, single?.Theme, tree, report, fitsContent, checksLayout, list, single?.Culture,
                compare);
            HostOptions.ValidateMode(request);
        }
        catch (ArgumentException ex)
        {
            return RejectArguments(ex.Message);
        }

        if (axaml is null)
        {
            if (request.IsSnapshot || (outputDir is not null))
            {
                return RejectArguments("The options need an AXAML file.");
            }

            axaml = StartView.FindInProjectFolder(Environment.CurrentDirectory, PathsOf(RecentFiles.ForCurrentUser()));
            if (axaml is null)
            {
                return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
            }
        }

        try
        {
            RecentFiles recent = RecentFiles.ForCurrentUser();
            if (Directory.Exists(axaml))
            {
                if (request.IsSnapshot)
                {
                    return RejectArguments("A snapshot needs an AXAML file, not a folder.");
                }

                axaml = StartView.Find(axaml, PathsOf(recent)) ?? throw new PreviewSetupException($"No AXAML view in '{axaml}'.");
            }

            if (request.IsSnapshot)
            {
                using QuietBuildDisplay quietDisplay = new();
                HostSession snapshotSession = HostSession.CreateDefault(recent.SettingsFile, quietDisplay);
                return snapshotSession.RunAsync(axaml, outputDir, recent.Add, request).GetAwaiter().GetResult();
            }

            using OnDemandUi ui = new(() => BuildAvaloniaApp().SetupWithoutStarting());
            HostSession session = HostSession.CreateDefault(recent.SettingsFile, new OnDemandBuildDisplay(ui, new LauncherDisplay(() => new LauncherWindow(recent))));
            return ui.Run(() => session.RunAsync(axaml, outputDir, recent.Add));
        }
        catch (PreviewSetupException ex)
        {
            Console.Error.WriteLine($"axview: {ex.Message}");
            return (int)ExitReason.SetupFailed;
        }
    }

    private static string[] PathsOf(RecentFiles recent) => [.. recent.Files.Select(file => file.Path)];

    // The next option is not a value. Without this rule, a missing file name gives a file with the name of the option.
    private static bool HasValue(string[] args, int index) =>
        (index + 1 < args.Length) && !args[index + 1].StartsWith('-');

    private static int RejectArguments(string message)
    {
        Console.Error.WriteLine($"axview: {message}");
        Console.Error.WriteLine(Usage);
        return (int)ExitReason.BadArguments;
    }

    private static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<PickerApp>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
