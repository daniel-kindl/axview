using AxView.Protocol;

namespace AxView.Picker;

/// <summary>The AXAML files the user opened last, newest first. The <see cref="Settings"/> file stores them.</summary>
internal sealed class RecentFiles(string settingsFile)
{
    public const int Capacity = 10;

    private readonly List<RecentFile> files = Load(settingsFile);

    /// <summary>The settings file that stores the list.</summary>
    public string SettingsFile { get; } = settingsFile;

    public IReadOnlyList<RecentFile> Files => files;

    /// <summary>The list in the settings file of the running app.</summary>
    public static RecentFiles ForCurrentUser() => new(SettingsLocation.ForCurrentUser());

    public void Add(string path)
    {
        string full = Path.GetFullPath(path);
        _ = files.RemoveAll(file => string.Equals(file.Path, full, FilePaths.Comparison));
        files.Insert(0, new RecentFile(full, DateOnly.FromDateTime(DateTime.Now)));
        if (files.Count > Capacity)
        {
            files.RemoveRange(Capacity, files.Count - Capacity);
        }

        (Settings.Load(SettingsFile) with
        {
            RecentFiles = [.. files.Select(file => file.Path)],
            RecentFileDays = files.Where(file => file.Opened is not null).ToDictionary(file => file.Path, file => file.Opened!.Value),
        }).Save(SettingsFile);
    }

    private static List<RecentFile> Load(string settingsFile)
    {
        Settings settings = Settings.Load(settingsFile);
        return [.. settings.RecentFiles.Select(
            path => new RecentFile(path, settings.RecentFileDays.TryGetValue(path, out DateOnly day) ? day : null))];
    }
}
