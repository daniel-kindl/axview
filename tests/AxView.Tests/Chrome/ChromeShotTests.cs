extern alias host;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;

using AxView.Building;
using AxView.Picker;
using AxView.Tests.Fixtures;
using AxView.Tests.Host;

using host::AxView.Chrome;
using host::AxView.Host.Rendering;
using host::AxView.Host.Startup;
using host::AxView.Host.UI;
using host::AxView.Protocol;

namespace AxView.Tests.Chrome;

/// <summary>Writes a PNG of each AxView window in each chrome look. An agent looks at the PNGs to check the chrome.</summary>
public sealed class ChromeShotTests
{
    private const string ViewXaml = """
        <StackPanel xmlns="https://github.com/avaloniaui" Margin="24" Spacing="8">
          <TextBlock Text="Sign in" FontSize="20" />
          <TextBox Watermark="User name" />
          <Button Content="Continue" />
        </StackPanel>
        """;

    private const string DataContextXaml = """
        <TextBlock xmlns="https://github.com/avaloniaui" xmlns:d="http://schemas.microsoft.com/expression/blend/2008"
                   xmlns:f="clr-namespace:AxView.Tests.Fixtures;assembly=AxView.Tests"
                   d:DataContext="{d:DesignInstance f:FixtureViewModel, IsDesignTimeCreatable=True}"
                   Margin="24" Text="{Binding Greeting}" />
        """;

    private const string BrokenXaml = """<StackPanel xmlns="https://github.com/avaloniaui"><Unknown /></StackPanel>""";

    public static TheoryData<ChromeLook> Looks => ChromeShots.Looks;

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void PreviewWindow_WithAView(ChromeLook look) => SavePreview("preview-view", DataContextXaml, look);

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void PreviewWindow_WithNoDataContext(ChromeLook look) => SavePreview("preview-no-datacontext", ViewXaml, look);

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void PreviewWindow_WithASizePreset(ChromeLook look) =>
        SavePreview("preview-size", ViewXaml, look, """{ "Size": { "Preset": "Custom", "Width": 480, "Height": 360 } }""");

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void PreviewWindow_WithAZoomAndStayOnTop(ChromeLook look) =>
        SavePreview("preview-zoom", ViewXaml, look, """{ "Size": { "Preset": "Custom", "Width": 480, "Height": 360 }, "Zoom": 150, "IsStayOnTop": true }""");

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void PreviewWindow_WithACollapsedSidebar(ChromeLook look) =>
        SavePreview("preview-collapsed", ViewXaml, look, """{ "IsSidebarCollapsed": true }""");

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void PreviewWindow_WithAnError(ChromeLook look) => SavePreview("preview-error", BrokenXaml, look);

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void LauncherWindow_WithRecentFiles(ChromeLook look)
    {
        using TempDir dir = new();
        RecentFiles recent = new(Path.Combine(dir.Path, "settings.json"));
        recent.Add(dir.Write("Desktop/Views/SettingsView.axaml"));
        recent.Add(dir.Write("Desktop/Views/MainView.axaml"));

        AssertSaved(() => new LauncherWindow(recent), "start-recent", look);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void PreviewWindow_WithTheSettings(ChromeLook look) =>
        SavePreview("preview-settings", ViewXaml, look, """{ "IsSettingsOpen": true, "SetDesignMode": true }""");

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void LauncherWindow_WithTheSettings(ChromeLook look)
    {
        using TempDir dir = new();
        LauncherWindow window = null!;
        AssertSaved(
            () => window = new LauncherWindow(new RecentFiles(Path.Combine(dir.Path, "settings.json"))),
            "start-settings",
            look,
            _ => OpenSettings(window));
    }

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void PreviewWindow_WithAnElementBelowThePointer(ChromeLook look) =>
        SavePreview("preview-hover", ViewXaml, look, prepare: HoverAnElement);

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void LauncherWindow_WithNoRecentFiles(ChromeLook look)
    {
        using TempDir dir = new();
        RecentFiles recent = new(Path.Combine(dir.Path, "settings.json"));

        AssertSaved(() => new LauncherWindow(recent), "start-empty", look);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void LauncherWindow_WithAnError(ChromeLook look)
    {
        using TempDir dir = new();
        RecentFiles recent = new(Path.Combine(dir.Path, "settings.json"));
        recent.Add(dir.Write("Desktop/Views/MainView.axaml"));

        AssertSaved(() => CreateStartWithError(recent), "start-error", look);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void LauncherWindow_DuringABuild(ChromeLook look)
    {
        using TempDir dir = new();
        LauncherWindow window = null!;
        AssertSaved(() => window = new LauncherWindow(new RecentFiles(Path.Combine(dir.Path, "settings.json"))), "build", look, _ => ShowBuild(window));
    }

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void PreviewWindow_WithASelectedElement(ChromeLook look) =>
        SavePreview("preview-inspect", ViewXaml, look, prepare: SelectAnElement);

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void PreviewWindow_DuringABuild(ChromeLook look)
    {
        FakeLauncherLink launcher = new();
        SavePreview("preview-build", ViewXaml, look, prepare: _ => launcher.Receive(new HostMessage(HostMessageKind.BuildStarted)), launcher: launcher);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void Icons_InEachSize(ChromeLook look) => AssertSaved(CreateIconWindow, "icons", look);

    private static Window CreateIconWindow()
    {
        StackPanel rows = new() { Margin = new Thickness(ChromeStyle.SpacingLarge), Spacing = ChromeStyle.SpacingMedium };
        foreach (ChromeIcon icon in Enum.GetValues<ChromeIcon>())
        {
            rows.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = ChromeStyle.SpacingLarge,
                Children =
                {
                    CreateIcon(icon, ChromeIcons.Size),
                    CreateIcon(icon, ChromeIcons.Size * 2),
                    new TextBlock { Text = icon.ToString(), VerticalAlignment = VerticalAlignment.Center },
                },
            });
        }

        return new Window { Width = 200, SizeToContent = SizeToContent.Height, Content = rows };
    }

    private static PathIcon CreateIcon(ChromeIcon icon, double size) =>
        new() { Width = size, Height = size, Data = ChromeIcons.CreateGeometry(icon) };

    private static void SavePreview(
        string name, string xaml, ChromeLook look, string? settingsJson = null, Action<Window>? prepare = null, ILauncherLink? launcher = null)
    {
        using TempDir view = new();
        string file = view.Write("Desktop/Views/MainView.axaml", xaml);
        _ = view.Write("Desktop/Views/SettingsView.axaml", ViewXaml);
        _ = view.Write("Desktop/Styles/Buttons.axaml", """<Styles xmlns="https://github.com/avaloniaui" />""");

        // The sidebar shows the name of the project folder.
        HostOptions options = new(file, Path.Combine(view.Path, "Desktop"), "AxView.Tests", null, "Loader.dll", null, null)
        {
            SettingsFile = settingsJson is null ? null : view.Write("settings.json", settingsJson),
        };
        ProjectSet projects = ProjectSet.Load(options);
        AppStyles appStyles = new(AppStylesCopy.None, () => AppStylesCopy.None, projects.CreateRenderers(DesignServices.None));

        AssertSaved(() => new PreviewWindow(options, projects, [], DesignServices.None, appStyles, launcher), name, look, prepare);
    }

    private static LauncherWindow CreateStartWithError(RecentFiles recent)
    {
        LauncherWindow window = new(recent);
        window.ShowMessage("The preview stopped with exit code 3. See the console output.");
        return window;
    }

    private static void ShowBuild(LauncherWindow window)
    {
        BuildPage build = window.ShowBuild("Desktop");
        build.Report("  Core -> /work/Core/bin/Debug/net8.0/Core.dll");
        build.Report("  Desktop -> /work/Desktop/bin/Debug/net8.0/Desktop.dll");
        build.Dispose();
        Dispatcher.UIThread.RunJobs();
    }

    private static void OpenSettings(Window window)
    {
        window.GetLogicalDescendants().OfType<ToggleButton>().Single(button => ToolTip.GetTip(button) is "Settings").IsChecked = true;
        Dispatcher.UIThread.RunJobs();
    }

    private static void HoverAnElement(Window window)
    {
        window.KeyPress(Key.I, RawInputModifiers.Control, PhysicalKey.None, null);
        TextBox box = window.GetVisualDescendants().OfType<TextBox>().Last();
        window.MouseMove(box.TranslatePoint(new Point(5, 5), window)!.Value);
        Dispatcher.UIThread.RunJobs();
    }

    private static void SelectAnElement(Window window)
    {
        window.KeyPress(Key.I, RawInputModifiers.Control, PhysicalKey.None, null);
        TextBox box = window.GetVisualDescendants().OfType<TextBox>().Last();
        box.Background = new SolidColorBrush(Colors.Teal, 0.4);
        window.MouseDown(box.TranslatePoint(new Point(5, 5), window)!.Value, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void AssertSaved(Func<Window> createWindow, string name, ChromeLook look, Action<Window>? prepare = null)
    {
        ChromeShot shot = ChromeShots.Save(createWindow, name, look, prepare);

        using Bitmap bitmap = new(shot.Png);
        Assert.Equal(shot.ClientSize.Width, bitmap.PixelSize.Width);
        Assert.Equal(shot.ClientSize.Height, bitmap.PixelSize.Height);
    }
}
