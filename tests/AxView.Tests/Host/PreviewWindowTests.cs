extern alias host;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

using AxView.Tests.Fixtures;

using host::AxView.Chrome;
using host::AxView.Host.Rendering;
using host::AxView.Host.Startup;
using host::AxView.Host.UI;
using host::AxView.Protocol;

namespace AxView.Tests.Host;

public sealed class PreviewWindowTests
{
    private const string TextBlockXaml = """<TextBlock xmlns="https://github.com/avaloniaui" Text="Hello" />""";

    [AvaloniaFact]
    public void Show_ShowsTheStateOfTheModel()
    {
        using TempDir view = new();
        string file = view.Write("Views/Main.axaml", TextBlockXaml);
        HostOptions options = new(file, view.Path, "AxView.Tests", null, "Loader.dll", null, null)
        {
            SettingsFile = Path.Combine(view.Path, "settings.json"),
        };
        ProjectSet projects = ProjectSet.Load(options);
        AppStyles appStyles = new(AppStylesCopy.None, () => AppStylesCopy.None, projects.CreateRenderers(DesignServices.None));
        PreviewWindow window = new(options, projects, [], DesignServices.None, appStyles);

        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.Close();

        Assert.Equal($"AxView - {Path.Combine("Views", "Main.axaml")}", window.Title);
        Assert.True(File.Exists(options.SettingsFile));
    }

    [AvaloniaFact]
    public void Toolbar_ShowsAboutAsAnIconButtonAtTheRightEdge()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);

        window.Show();
        Dispatcher.UIThread.RunJobs();
        Button about = window.GetLogicalDescendants().OfType<Button>().Single(button => ToolTip.GetTip(button) is "About AxView");
        Point? rightEdge = about.TranslatePoint(new Point(about.Bounds.Width, 0), window);
        window.Close();

        Point edge = Assert.NotNull(rightEdge);
        Assert.InRange(edge.X, window.ClientSize.Width - ChromeStyle.SpacingLarge, window.ClientSize.Width);
        Assert.InRange(rightEdge.Value.X, window.ClientSize.Width - ChromeStyle.SpacingLarge, window.ClientSize.Width);
    }

    // 520 with Fit and 640 with a preset covered the About button. 800 with the open sidebar has about the same toolbar width.
    [AvaloniaTheory]
    [InlineData(520, "Fit", true)]
    [InlineData(520, "Phone", true)]
    [InlineData(640, "Phone", true)]
    [InlineData(800, "Desktop", false)]
    public void Toolbar_InANarrowWindow_ShowsEachControlWithoutAnOverlap(double width, string preset, bool isSidebarCollapsed)
    {
        using TempDir view = new();

        ToolbarBounds toolbar = MeasureToolbar(view, width, preset, isSidebarCollapsed);

        Assert.All(toolbar.Switches, bounds => Assert.InRange(bounds.Right, 0, toolbar.About.Left));
        Assert.All(toolbar.Switches, bounds => Assert.Single(toolbar.Switches, other => other.Intersects(bounds)));
        Assert.All(toolbar.Switches, bounds => Assert.InRange(bounds.Bottom, 0, toolbar.PreviewTop));
    }

    [AvaloniaFact]
    public void Toolbar_InAWideWindow_KeepsOneRow()
    {
        using TempDir view = new();

        ToolbarBounds toolbar = MeasureToolbar(view, 1280, "Phone", isSidebarCollapsed: false);

        Assert.All(toolbar.Switches, bounds => Assert.Equal(toolbar.About.Center.Y, bounds.Center.Y, 1.0));
    }

    [AvaloniaFact]
    public void Toolbar_ShowsEachGroupWithAnIconOrALabel_AndSeparators()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);

        Panel themeGroup = GroupOf<ThemeSwitch>(window);
        Panel sizeGroup = GroupOf<PreviewSizeSwitch>(window);
        Panel dataContextGroup = GroupOf<ViewModelSwitch>(window);

        Assert.Equal("Preview theme", ToolTip.GetTip(Assert.IsType<PathIcon>(themeGroup.Children[0])));
        Assert.Equal("Preview size", ToolTip.GetTip(Assert.IsType<PathIcon>(sizeGroup.Children[0])));
        Assert.Equal("DataContext", Assert.IsType<TextBlock>(dataContextGroup.Children[0]).Text);
        Panel groups = Assert.IsType<Panel>(themeGroup.Parent, exactMatch: false);
        Assert.Equal([themeGroup, sizeGroup, dataContextGroup], groups.Children.Where(child => child is not Border));
        Assert.Equal(2, groups.Children.OfType<Border>().Count());
        _ = Assert.IsType<Border>(groups.Children[1]);
        _ = Assert.IsType<Border>(groups.Children[3]);
    }

    [AvaloniaFact]
    public void Sidebar_ShowsTheOpenButtonAsAnIconButtonInTheHeader()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);

        Button open = ButtonOf(window, "Open an AXAML file");

        _ = Assert.IsType<PathIcon>(open.Content);
        DockPanel header = open.GetLogicalAncestors().OfType<DockPanel>().First();
        TextBlock projectName = header.GetLogicalDescendants().OfType<TextBlock>().Single();
        Assert.Equal(view.Path, ToolTip.GetTip(projectName));
    }

    [AvaloniaFact]
    public void Filter_ShowsASearchIcon()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);

        TextBox filter = window.GetLogicalDescendants().OfType<TextBox>().Single();

        _ = Assert.IsType<PathIcon>(filter.InnerLeftContent);
    }

    [AvaloniaFact]
    public void CollapseSidebar_HidesTheSidebar_AndExpandShowsItAgain()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        TextBox filter = window.GetLogicalDescendants().OfType<TextBox>().Single();
        Button expand = ButtonOf(window, "Expand the sidebar");
        bool isExpandShownFirst = IsShown(expand);

        ButtonOf(window, "Collapse the sidebar").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        bool isFilterShownCollapsed = IsShown(filter);
        bool isExpandShownCollapsed = IsShown(expand);
        expand.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        bool isFilterShownExpanded = IsShown(filter);
        bool isExpandShownExpanded = IsShown(expand);
        window.Close();

        Assert.False(isExpandShownFirst);
        Assert.False(isFilterShownCollapsed);
        Assert.True(isExpandShownCollapsed);
        Assert.True(isFilterShownExpanded);
        Assert.False(isExpandShownExpanded);
    }

    [AvaloniaFact]
    public void CollapsedSidebar_StaysCollapsedInTheNextWindow()
    {
        using TempDir view = new();
        string settingsFile = Path.Combine(view.Path, "settings.json");
        PreviewWindow first = CreateWindow(view, settingsFile);
        first.Show();
        Dispatcher.UIThread.RunJobs();
        ButtonOf(first, "Collapse the sidebar").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        first.Close();

        PreviewWindow next = CreateWindow(view, settingsFile);

        Assert.True(Settings.Load(settingsFile).IsSidebarCollapsed);
        Assert.False(IsShown(next.GetLogicalDescendants().OfType<TextBox>().Single()));
    }

    [AvaloniaFact]
    public void Shortcuts_ChangeTheZoom_TheSidebar_AndStayOnTop()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        ZoomSwitch zoom = window.GetLogicalDescendants().OfType<ZoomSwitch>().Single();
        TextBox filter = window.GetLogicalDescendants().OfType<TextBox>().Single();

        Press(window, Key.Add, RawInputModifiers.Control);
        int zoomedIn = zoom.Percent;
        Press(window, Key.D0, RawInputModifiers.Control);
        int reset = zoom.Percent;
        Press(window, Key.Subtract, RawInputModifiers.Control);
        int zoomedOut = zoom.Percent;
        Press(window, Key.T, RawInputModifiers.Control);
        bool isOnTop = window.Topmost;
        Press(window, Key.B, RawInputModifiers.Control);
        bool isFilterShownCollapsed = IsShown(filter);
        Press(window, Key.F, RawInputModifiers.Control);
        bool isFilterShown = IsShown(filter);
        bool isFilterFocused = filter.IsFocused;
        Press(window, Key.T, RawInputModifiers.Control);
        bool isOnTopLast = window.Topmost;
        window.Close();

        Assert.Equal(125, zoomedIn);
        Assert.Equal(100, reset);
        Assert.Equal(75, zoomedOut);
        Assert.True(isOnTop);
        Assert.False(isFilterShownCollapsed);
        Assert.True(isFilterShown);
        Assert.True(isFilterFocused);
        Assert.False(isOnTopLast);
    }

    [AvaloniaFact]
    public void Shortcut_ThatTheViewHandles_DoesNotRunTheCommand()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        TextBox filter = window.GetLogicalDescendants().OfType<TextBox>().Single();
        _ = filter.Focus();
        filter.KeyDown += (_, e) => e.Handled = true;

        Press(window, Key.T, RawInputModifiers.Control);
        bool isOnTop = window.Topmost;
        window.Close();

        Assert.False(isOnTop);
    }

    [AvaloniaFact]
    public void F5_LoadsTheShownFileAgain()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        PreviewScope scope = window.GetLogicalDescendants().OfType<PreviewScope>().Single();
        object? first = scope.Content;

        Press(window, Key.F5, RawInputModifiers.None);
        object? reloaded = scope.Content;
        window.Close();

        _ = Assert.IsType<TextBlock>(first);
        _ = Assert.IsType<TextBlock>(reloaded);
        Assert.NotSame(first, reloaded);
    }

    [AvaloniaFact]
    public void ZoomAndStayOnTop_StayInTheNextWindow()
    {
        using TempDir view = new();
        string settingsFile = Path.Combine(view.Path, "settings.json");
        PreviewWindow first = CreateWindow(view, settingsFile);
        first.Show();
        Dispatcher.UIThread.RunJobs();
        first.GetLogicalDescendants().OfType<ZoomSwitch>().Single().Percent = 150;
        first.GetLogicalDescendants().OfType<ToggleButton>().Single(button => ToolTip.GetTip(button) is "Stay on top").IsChecked = true;
        first.Close();

        PreviewWindow next = CreateWindow(view, settingsFile);

        Assert.Equal(150, Settings.Load(settingsFile).Zoom);
        Assert.Equal(1.5, next.GetLogicalDescendants().OfType<PreviewStage>().Single().Zoom);
        Assert.True(next.Topmost);
    }

    [AvaloniaTheory]
    [InlineData(520)]
    [InlineData(1280)]
    public void Toolbar_ShowsTheZoomNextToTheSize_AndThePinNextToAbout(double width)
    {
        using TempDir view = new();

        ToolbarBounds toolbar = MeasureToolbar(view, width, "Phone", isSidebarCollapsed: width < 800);

        Assert.InRange(toolbar.Zoom.Left, toolbar.Switches[1].Right, toolbar.StayOnTop.Left);
        Assert.InRange(toolbar.Zoom.Right, 0, toolbar.StayOnTop.Left);
        Assert.InRange(toolbar.StayOnTop.Right, 0, toolbar.About.Left);
    }

    [AvaloniaFact]
    public void StatusBar_ShowsTheStatus_TheOutputFolder_AndTheBadge_WithSeparators()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);

        string outputDirectory = Path.GetDirectoryName(typeof(PreviewWindowTests).Assembly.Location)!;
        TextBlock output = window.GetLogicalDescendants().OfType<TextBlock>().Single(text => text.Text == $"Output: {outputDirectory}");
        Panel statusBar = Assert.IsType<Panel>(output.Parent, exactMatch: false);
        Border badge = statusBar.Children.OfType<Border>().Single(border => border.Child is TextBlock { Text: "No DataContext" });
        TextBlock status = statusBar.Children.OfType<TextBlock>().Single(text => text != output);

        Assert.StartsWith("Rendered", status.Text, StringComparison.Ordinal);
        Assert.Equal(outputDirectory, ToolTip.GetTip(output));
        Assert.Equal(ChromeStyle.PillCornerRadius, badge.CornerRadius.TopLeft);
        Assert.Equal(2, statusBar.Children.OfType<Border>().Count(border => border.Width == 1));
    }

    private static PreviewWindow CreateWindow(TempDir view, string? settingsFile = null)
    {
        string file = view.Write("Views/Main.axaml", TextBlockXaml);
        HostOptions options = new(file, view.Path, "AxView.Tests", null, "Loader.dll", null, null) { SettingsFile = settingsFile };
        ProjectSet projects = ProjectSet.Load(options);
        AppStyles appStyles = new(AppStylesCopy.None, () => AppStylesCopy.None, projects.CreateRenderers(DesignServices.None));
        return new PreviewWindow(options, projects, [], DesignServices.None, appStyles);
    }

    // The controls need a theme to have their real size. The other tests run with no theme.
    private static ToolbarBounds MeasureToolbar(TempDir view, double width, string preset, bool isSidebarCollapsed)
    {
        string settings = $$"""{ "Size": { "Preset": "{{preset}}" }, "IsSidebarCollapsed": {{(isSidebarCollapsed ? "true" : "false")}} }""";
        string settingsFile = view.Write("settings.json", settings);
        Application app = Application.Current ?? throw new InvalidOperationException("The headless app is not running.");
        FluentTheme theme = [];
        app.Styles.Add(theme);
        try
        {
            PreviewWindow window = CreateWindow(view, settingsFile);
            window.Width = width;
            window.Show();
            Dispatcher.UIThread.RunJobs();
            Control[] switches =
            [
                window.GetLogicalDescendants().OfType<ThemeSwitch>().Single(),
                window.GetLogicalDescendants().OfType<PreviewSizeSwitch>().Single(),
                window.GetLogicalDescendants().OfType<ViewModelSwitch>().Single(),
            ];
            PreviewStage stage = window.GetLogicalDescendants().OfType<PreviewStage>().Single();
            ToolbarBounds bounds = new(
                [.. switches.Select(control => BoundsIn(window, control))],
                BoundsIn(window, ButtonOf(window, "About AxView")),
                BoundsIn(window, stage).Top,
                BoundsIn(window, window.GetLogicalDescendants().OfType<ZoomSwitch>().Single()),
                BoundsIn(window, ButtonOf(window, "Stay on top")));
            window.Close();
            return bounds;
        }
        finally
        {
            _ = app.Styles.Remove(theme);
        }
    }

    private static void Press(Window window, Key key, RawInputModifiers modifiers)
    {
        window.KeyPress(key, modifiers, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static Rect BoundsIn(Window window, Control control) =>
        new(Assert.NotNull(control.TranslatePoint(default, window)), control.Bounds.Size);

    private static Button ButtonOf(Window window, string tip) =>
        window.GetLogicalDescendants().OfType<Button>().Single(button => Equals(ToolTip.GetTip(button), tip));

    // The test app has no theme. Thus IsEffectivelyVisible does not see a hidden logical parent in a template.
    private static bool IsShown(Control control) =>
        control.IsVisible && control.GetLogicalAncestors().OfType<Control>().All(ancestor => ancestor.IsVisible);

    private static Panel GroupOf<TSwitch>(Window window)
        where TSwitch : Control
    {
        TSwitch control = window.GetLogicalDescendants().OfType<TSwitch>().Single();
        return Assert.IsType<Panel>(control.Parent, exactMatch: false);
    }

    private sealed record ToolbarBounds(IReadOnlyList<Rect> Switches, Rect About, double PreviewTop, Rect Zoom, Rect StayOnTop);
}
