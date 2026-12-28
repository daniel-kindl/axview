using System.Text.Json;
using System.Text.Json.Serialization;

namespace AxView.Protocol;

/// <summary>The AxView settings. The launcher and the host both read and write one JSON file.</summary>
/// <remarks>
/// The file is JSON. Each value is optional. Enum values are names:
/// <code>
/// {
///   "RecentFiles": [ "/src/Ui/Views/Main.axaml" ],
///   "RecentFileDays": { "/src/Ui/Views/Main.axaml": "2026-12-28" },
///   "Window": { "Mode": "Maximized", "X": 10, "Y": 20, "Width": 1280, "Height": 800 },
///   "Theme": "Dark",
///   "Size": { "Preset": "Custom", "Width": 500, "Height": 300 },
///   "Zoom": 150,
///   "WindowTheme": "Dark",
///   "ViewModels": { "/src/Ui/Views/Main.axaml": "Ui.ViewModels.MainViewModel" },
///   "IsSidebarCollapsed": true,
///   "IsStayOnTop": true,
///   "IsSettingsOpen": true,
///   "RunAppStartup": true,
///   "SetDesignMode": true
/// }
/// </code>
/// Each change loads the file again, changes one value, and saves the file.
/// Thus the launcher and the host keep the values of the other.
/// </remarks>
internal sealed record Settings
{
    /// <summary>The zoom that shows the preview in its real size, in percent.</summary>
    public const int DefaultZoom = 100;

    private static readonly JsonSerializerOptions jsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>The settings when the file is missing or not valid.</summary>
    public static Settings Default { get; } = new();

    /// <summary>The AXAML files that the user opened last, newest first.</summary>
    public IReadOnlyList<string> RecentFiles { get; init; } = [];

    /// <summary>The day of the last opening of each recent file: full file path to day. A file of an older AxView version has no day.</summary>
    public IReadOnlyDictionary<string, DateOnly> RecentFileDays { get; init; } = new Dictionary<string, DateOnly>();

    /// <summary>The last state and bounds of the preview window, or null to let the host select them.</summary>
    public WindowPlacement? Window { get; init; }

    /// <summary>The theme variant that the user selected last.</summary>
    public PreviewTheme Theme { get; init; }

    /// <summary>The preview size that the user selected last.</summary>
    public PreviewSize Size { get; init; } = PreviewSize.Fit;

    /// <summary>The preview zoom that the user selected last, in percent.</summary>
    /// <remarks>The preview window selects the nearest zoom of its list.</remarks>
    public int Zoom { get; init; } = DefaultZoom;

    /// <summary>The theme variant of the AxView window. Default is the variant of the system. The preview does not follow it.</summary>
    public PreviewTheme WindowTheme { get; init; }

    /// <summary>The ViewModel type that the user selected for each AXAML file: full file path to full type name.</summary>
    /// <remarks>A file with no item uses the DataContext from its XAML.</remarks>
    public IReadOnlyDictionary<string, string> ViewModels { get; init; } = new Dictionary<string, string>();

    /// <summary>True when the user collapsed the sidebar of the preview window.</summary>
    public bool IsSidebarCollapsed { get; init; }

    /// <summary>True when the preview window stays above the other windows.</summary>
    public bool IsStayOnTop { get; init; }

    /// <summary>True when the settings were open at a restart of the host. The next window opens them again.</summary>
    public bool IsSettingsOpen { get; init; }

    /// <summary>True to call OnFrameworkInitializationCompleted of the target app. Its ApplicationLifetime is null.</summary>
    /// <remarks>The default is false.</remarks>
    public bool RunAppStartup { get; init; }

    /// <summary>True to set <c>Design.IsDesignMode</c> in the preview. App code that checks the flag then runs its design path.</summary>
    /// <remarks>
    /// The default is false, because some controls draw nothing in design mode.
    /// For example, LiveCharts draws no chart.
    /// </remarks>
    public bool SetDesignMode { get; init; }

    /// <summary>Reads the settings file.</summary>
    /// <returns>The settings, or <see cref="Default"/> when the file is missing or not JSON. A value that is not valid gets its default.</returns>
    public static Settings Load(string path)
    {
        if (!File.Exists(path))
        {
            return Default;
        }

        try
        {
            Settings? settings = Parse(File.ReadAllText(path));

            // JSON can set a value to null. The settings must not stop the app.
            return settings is null
                ? Default
                : settings with
                {
                    RecentFiles = settings.RecentFiles ?? [],
                    RecentFileDays = settings.RecentFileDays ?? new Dictionary<string, DateOnly>(),
                    Size = settings.Size ?? PreviewSize.Fit,
                    ViewModels = settings.ViewModels ?? new Dictionary<string, string>(),
                };
        }
        catch (JsonException)
        {
            // A corrupt file only loses the settings. It must not stop the app.
            return Default;
        }
    }

    private static Settings? Parse(string text)
    {
        try
        {
            return JsonSerializer.Deserialize<Settings>(text, jsonOptions);
        }
        catch (JsonException)
        {
            // The user can edit the file. One wrong value must not lose the other values.
            using JsonDocument document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            // The text of a property is its name and its value. A name can be in the file two times. The last value then wins.
            IEnumerable<string> valid = document.RootElement.EnumerateObject().Select(property => property.ToString()).Where(IsValid);
            return JsonSerializer.Deserialize<Settings>(CreateObject(string.Join(',', valid)), jsonOptions);
        }
    }

    private static string CreateObject(string properties) => $"{{{properties}}}";

    private static bool IsValid(string property)
    {
        try
        {
            _ = JsonSerializer.Deserialize<Settings>(CreateObject(property), jsonOptions);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>Writes the settings file. Makes the folder if necessary.</summary>
    public void Save(string path)
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, JsonSerializer.Serialize(this, jsonOptions));
    }
}
