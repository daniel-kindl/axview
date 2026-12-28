using System.Diagnostics.CodeAnalysis;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

using AxView.Building;
using AxView.Chrome;
using AxView.Hosting;
using AxView.Protocol;
using AxView.Resolution;

namespace AxView.Picker;

/// <summary>The window of the launcher: the start page, and the build of the app before the first preview.</summary>
/// <remarks>
/// It has the place, the size and the colors of the preview window. It hides when the preview window shows.
/// Thus the user sees one window.
/// </remarks>
[SuppressMessage("Design", "CA1001", Justification = "The session disposes the build that it shows. The other source has no timer. A window has no Dispose.")]
internal sealed class LauncherWindow : Window
{
    private const double DefaultWidth = 1280;
    private const double DefaultHeight = 800;
    private const string StartTitle = "AxView";

    private readonly RecentFiles recent;
    private readonly StartPage startPage = new();
    private readonly AboutInfo info = AboutInfo.Read(typeof(AboutInfo).Assembly);
    private readonly SettingsPanel settingsPanel;
    private readonly ContentControl page = new()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch,
    };

    private readonly TextBlock status = new() { FontWeight = FontWeight.Medium, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock statusDetail = new() { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly WindowPlacementTracker placement;
    private readonly CancellationTokenSource closed = new();
    private BuildPage? build;
    private bool isSessionRunning;

    /// <summary>Creates the window with the start page.</summary>
    /// <param name="recent">The recent files. Their settings file also has the place of the window.</param>
    public LauncherWindow(RecentFiles recent)
    {
        this.recent = recent;
        settingsPanel = new SettingsPanel(info);
        Title = StartTitle;
        Icon = AppIcon.Get();
        Width = DefaultWidth;
        Height = DefaultHeight;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Resources.MergedDictionaries.Add(ChromeStyle.CreateResources());
        ChromeStyle.SetBrush(this, BackgroundProperty, ChromeStyle.WindowBrushKey);
        ApplySettings();
        placement = new WindowPlacementTracker(this);

        startPage.OpenRequested += async (_, _) => await PickAsync();
        startPage.FileSelected += async (_, file) => await PreviewAsync(file.Path);
        startPage.ShowRecentFiles(recent.Files);
        page.Content = startPage;
        Border statusBar = CreateStatusBar();
        DockPanel.SetDock(statusBar, Dock.Bottom);
        DockPanel content = new() { Children = { statusBar, settingsPanel, page } };
        DockPanel.SetDock(settingsPanel, Dock.Right);
        ChromeControlStyles.Apply(content);
        Content = content;
        Opened += (_, _) => startPage.FocusRecentFiles();
    }

    /// <summary>Gets the token that stops the session, because the user closed the window before the preview shows.</summary>
    public CancellationToken ClosedByUser => closed.Token;

    /// <summary>Shows the build of the app before the preview. A close of the window cancels the build.</summary>
    /// <param name="appName">The assembly name of the app.</param>
    /// <returns>The progress. The window stays after the build, until the caller hides it.</returns>
    public BuildPage ShowBuild(string appName)
    {
        isSessionRunning = true;
        build = new BuildPage(appName);

        // The preview window opens at the place of this window.
        build.Stopped += (_, _) => SavePlacement();
        page.Content = build;
        Title = "AxView - Building";
        ShowStatus("Building", appName);
        if (closed.IsCancellationRequested)
        {
            // The user closed the window before this build. Nothing needs its result.
            build.Cancel();
        }
        else if (!IsVisible)
        {
            Show();
        }

        return build;
    }

    /// <summary>Shows an error message on the start page, for example when the preview stops with an error.</summary>
    /// <param name="text">The message.</param>
    public void ShowMessage(string text) => startPage.ShowMessage(text);

    /// <inheritdoc />
    /// <remarks>The preview window has the same keys for the settings.</remarks>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        bool isToggle = e.Key == Key.OemComma && e.KeyModifiers == CommandKey.Modifiers;
        if (!e.Handled && (isToggle || (e.Key == Key.Escape && settingsPanel.IsVisible)))
        {
            e.Handled = true;

            // The gear button follows the panel, and loads the settings.
            settingsPanel.IsVisible = !settingsPanel.IsVisible;
        }
    }

    /// <inheritdoc />
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);

        // The session must stop its processes first. Then the window closes.
        if (isSessionRunning && e.CloseReason == WindowCloseReason.WindowClosing)
        {
            e.Cancel = true;
            closed.Cancel();
            build?.Cancel();
            Hide();
        }
    }

    private Border CreateStatusBar()
    {
        TextBlock version = new() { Text = $"AxView {info.Version}", VerticalAlignment = VerticalAlignment.Center };
        ToggleButton settingsButton = ChromeControls.CreateIconToggle(ChromeIcon.Settings, "Settings");
        settingsButton.IsCheckedChanged += (_, _) => ShowSettings(settingsButton.IsChecked == true);
        settingsPanel.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty)
            {
                settingsButton.IsChecked = settingsPanel.IsVisible;
            }
        };
        settingsPanel.Changed += (_, change) => OnSettingsChanged(change);
        foreach (TextBlock text in new[] { version, statusDetail })
        {
            ChromeStyle.SetBrush(text, TextBlock.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
        }

        StackPanel right = new() { Orientation = Orientation.Horizontal, Spacing = ChromeStyle.SpacingSmall, Children = { version, settingsButton } };
        DockPanel.SetDock(right, Dock.Right);
        statusDetail.Margin = new Thickness(ChromeStyle.SpacingLarge, 0);
        Border bar = new()
        {
            Height = ChromeControlStyles.ControlHeight,
            Padding = new Thickness(ChromeStyle.SpacingLarge, 0, ChromeStyle.SpacingSmall, 0),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Child = new DockPanel { Children = { right, status, statusDetail } },
        };
        _ = bar.SetValue(TextElement.FontSizeProperty, ChromeStyle.FontSizeNormal);
        ChromeStyle.SetBrush(bar, Border.BorderBrushProperty, ChromeStyle.BorderBrushKey);
        return bar;
    }

    // Another window can change the values while the panel is hidden.
    private void ShowSettings(bool isShown)
    {
        if (isShown)
        {
            Settings settings = Settings.Load(recent.SettingsFile);
            RequestedThemeVariant = ChromeStyle.VariantOf(settings.WindowTheme);
            settingsPanel.Show(settings);
        }

        settingsPanel.IsVisible = isShown;
    }

    private void OnSettingsChanged(Func<Settings, Settings> change)
    {
        RequestedThemeVariant = ChromeStyle.VariantOf(settingsPanel.WindowTheme);
        SaveSettings(change);
    }

    // The settings file must not stop the window. A failed write only loses the changed values.
    private void SaveSettings(Func<Settings, Settings> change)
    {
        try
        {
            change(Settings.Load(recent.SettingsFile)).Save(recent.SettingsFile);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"axview: cannot save the settings: {ex.Message}");
        }
    }

    private async Task PickAsync()
    {
        IReadOnlyList<IStorageFile> picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open AXAML file",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("AXAML") { Patterns = ["*.axaml"] }],
        });
        string? path = picked.Count == 1 ? picked[0].TryGetLocalPath() : null;
        if (path is not null)
        {
            await PreviewAsync(path);
        }
    }

    private async Task PreviewAsync(string path)
    {
        if (isSessionRunning)
        {
            return;
        }

        isSessionRunning = true;
        startPage.ShowMessage(null);
        startPage.IsEnabled = false;
        ShowStatus("Opening", Path.GetFileName(path));
        SavePlacement();
        string message;
        try
        {
            HostSession session = HostSession.CreateDefault(recent.SettingsFile, new LauncherDisplay(this));
            int exitCode = await session.RunAsync(path, outputDir: null, recent.Add);
            if (exitCode == 0)
            {
                CloseAfterSession();
                return;
            }

            message = $"The preview stopped with exit code {exitCode}. See the console output.";
        }
        catch (PreviewSetupException ex)
        {
            message = ex.Message;
        }

        if (closed.IsCancellationRequested)
        {
            CloseAfterSession();
            return;
        }

        ShowStart(message);
    }

    private void CloseAfterSession()
    {
        isSessionRunning = false;
        Close();
    }

    private void ShowStart(string message)
    {
        isSessionRunning = false;
        build = null;
        Title = StartTitle;
        ShowStatus(string.Empty, string.Empty);
        startPage.IsEnabled = true;
        startPage.ShowMessage(message);
        startPage.ShowRecentFiles(recent.Files);
        page.Content = startPage;

        // The user can change the place and the colors in the preview window.
        ApplySettings();
        Show();
    }

    private void ShowStatus(string text, string detail)
    {
        status.Text = text;
        statusDetail.Text = detail;
    }

    private void ApplySettings()
    {
        Settings settings = Settings.Load(recent.SettingsFile);
        RequestedThemeVariant = ChromeStyle.VariantOf(settings.WindowTheme);
        settingsPanel.Show(settings);
        if (settings.Window is not null)
        {
            WindowPlacementTracker.Apply(this, settings.Window);
        }
    }

    private void SavePlacement() => SaveSettings(settings => settings with { Window = placement.GetPlacement() });
}
