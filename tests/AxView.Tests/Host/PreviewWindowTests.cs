extern alias host;

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;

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

    private const string InspectedXaml = """
        <Canvas xmlns="https://github.com/avaloniaui" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
          <Border x:Name="save" Width="100" Height="40" Margin="MARGIN" Background="Red" />
        </Canvas>
        """;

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
    public void Toolbar_ShowsTheSettingsButtonAtTheRightEdge()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);

        window.Show();
        Dispatcher.UIThread.RunJobs();
        Button settings = window.GetLogicalDescendants().OfType<Button>().Single(button => ToolTip.GetTip(button) is "Settings");
        Point? rightEdge = settings.TranslatePoint(new Point(settings.Bounds.Width, 0), window);
        window.Close();

        Point edge = Assert.NotNull(rightEdge);
        Assert.InRange(edge.X, window.ClientSize.Width - ChromeStyle.SpacingLarge, window.ClientSize.Width);
        Assert.InRange(rightEdge.Value.X, window.ClientSize.Width - ChromeStyle.SpacingLarge, window.ClientSize.Width);
    }

    // 520 with Fit and 640 with a preset covered the last button. 800 with the open sidebar has about the same toolbar width.
    [AvaloniaTheory]
    [InlineData(520, "Fit", true)]
    [InlineData(520, "Phone", true)]
    [InlineData(520, "Custom", true)]
    [InlineData(640, "Phone", true)]
    [InlineData(800, "Desktop", false)]
    public void Toolbar_InANarrowWindow_ShowsEachControlWithoutAnOverlap(double width, string preset, bool isSidebarCollapsed)
    {
        using TempDir view = new();

        ToolbarBounds toolbar = MeasureToolbar(view, width, preset, isSidebarCollapsed);

        Assert.All(toolbar.Switches, bounds => Assert.InRange(bounds.Right, 0, toolbar.StayOnTop.Left));
        Assert.All(toolbar.Switches, bounds => Assert.Single(toolbar.Switches, other => other.Intersects(bounds)));
        Assert.All(toolbar.Switches, bounds => Assert.InRange(bounds.Bottom, 0, toolbar.PreviewTop));
    }

    [AvaloniaFact]
    public void Toolbar_InAWideWindow_KeepsOneRow()
    {
        using TempDir view = new();

        ToolbarBounds toolbar = MeasureToolbar(view, 1280, "Phone", isSidebarCollapsed: false);

        Assert.All(toolbar.Switches, bounds => Assert.Equal(toolbar.Settings.Center.Y, bounds.Center.Y, 1.0));
    }

    [AvaloniaFact]
    public void Toolbar_ShowsEachGroupWithAnIcon()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);

        Panel themeGroup = GroupOf<ThemeSwitch>(window);
        Panel sizeGroup = GroupOf<PreviewSizeSwitch>(window);
        Panel zoomGroup = GroupOf<ZoomSwitch>(window);
        Panel dataContextGroup = GroupOf<ViewModelSwitch>(window);

        Assert.Equal("Preview theme", ToolTip.GetTip(Assert.IsType<PathIcon>(themeGroup.Children[0])));
        Assert.Equal("Preview size", ToolTip.GetTip(Assert.IsType<PathIcon>(sizeGroup.Children[0])));
        Assert.Equal("Preview zoom", ToolTip.GetTip(Assert.IsType<PathIcon>(zoomGroup.Children[0])));
        Assert.Equal("DataContext", ToolTip.GetTip(Assert.IsType<PathIcon>(dataContextGroup.Children[0])));
        Panel groups = Assert.IsType<Panel>(themeGroup.Parent, exactMatch: false);
        Assert.Equal([themeGroup, sizeGroup, zoomGroup, dataContextGroup], groups.Children);
    }

    [AvaloniaFact]
    public void FileList_ShowsTheNameOfEachFolder_ThatTheUserCannotSelect()
    {
        using TempDir view = new();
        _ = view.Write("Styles/Buttons.axaml", """<Styles xmlns="https://github.com/avaloniaui" />""");
        _ = view.Write("Shell.axaml", TextBlockXaml);
        PreviewWindow window = CreateWindow(view);
        ListBox list = window.GetLogicalDescendants().OfType<ListBox>().Single();

        Assert.Equal(["Control gallery", "Shell", "[Styles]", "Buttons", "[Views]", "Main"], list.Items.Select(NameOf));
        Assert.Equal("Main", NameOf(list.SelectedItem));
    }

    [AvaloniaFact]
    public void FileList_KeyDown_GoesOverTheNameOfAFolder()
    {
        using TempDir view = new();
        _ = view.Write("Zebra/Last.axaml", TextBlockXaml);
        bool isFolderEnabled = true;
        object? selected = null;
        WithTheme(() =>
        {
            PreviewWindow window = CreateWindow(view);
            window.Show();
            Dispatcher.UIThread.RunJobs();
            ListBox list = window.GetLogicalDescendants().OfType<ListBox>().Single();
            isFolderEnabled = list.ContainerFromIndex(list.SelectedIndex + 1)!.IsEnabled;
            _ = list.ContainerFromIndex(list.SelectedIndex)!.Focus();
            Press(window, Key.Down, RawInputModifiers.None);
            selected = list.SelectedItem;
            window.Close();
        });

        Assert.False(isFolderEnabled);
        Assert.Equal("Last", NameOf(selected));
    }

    [AvaloniaFact]
    public void WindowTheme_ChangesTheWindow_StaysInTheNextWindow_AndKeepsThePreview()
    {
        using TempDir view = new();
        string settingsFile = Path.Combine(view.Path, "settings.json");
        PreviewWindow first = CreateWindow(view, settingsFile);
        first.Show();
        Dispatcher.UIThread.RunJobs();
        ThemeVariant system = first.ActualThemeVariant;
        ChooseWindowTheme(first, first.ActualThemeVariant == ThemeVariant.Dark ? "Light" : "Dark");
        ThemeVariant window = first.ActualThemeVariant;
        ThemeVariant preview = first.GetLogicalDescendants().OfType<PreviewScope>().Single().ActualThemeVariant;
        first.Close();

        PreviewWindow next = CreateWindow(view, settingsFile);

        Assert.NotEqual(system, window);
        Assert.Equal(system, preview);
        Assert.Equal(window, next.ActualThemeVariant);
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
    public void Filter_Empty_ShowsAHintInTheMutedTextColor()
    {
        using TempDir view = new();
        double opacity = 0;
        Color color = default;
        Color muted = default;
        WithTheme(() =>
        {
            PreviewWindow window = CreateWindow(view);
            window.RequestedThemeVariant = ThemeVariant.Light;
            window.Show();
            Dispatcher.UIThread.RunJobs();
            TextBox filter = window.GetLogicalDescendants().OfType<TextBox>().First(box => box.InnerLeftContent is PathIcon);
            TextBlock hint = filter.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "Filter" && text.IsEffectivelyVisible);
            opacity = hint.Opacity;
            color = ColorOf(hint.Foreground);
            muted = ColorOf(filter.FindResource(ThemeVariant.Light, ChromeStyle.MutedTextBrushKey));
            window.Close();
        });

        Assert.Equal(muted, color);
        Assert.Equal(1.0, opacity);
    }

    [AvaloniaFact]
    public void WindowTheme_AnAppWithoutAWindowTheme_KeepsTheColorsOfThePreview()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        PreviewFrame frame = window.GetLogicalDescendants().OfType<PreviewFrame>().Single();
        (Color Background, Color Foreground) before = (ColorOf(frame.Background), ColorOf(frame.Foreground));
        Color windowBefore = ColorOf(window.Background);

        ChooseWindowTheme(window, window.ActualThemeVariant == ThemeVariant.Dark ? "Light" : "Dark");
        Dispatcher.UIThread.RunJobs();
        (Color Background, Color Foreground) after = (ColorOf(frame.Background), ColorOf(frame.Foreground));
        Color windowAfter = ColorOf(window.Background);
        window.Close();

        Assert.NotEqual(windowBefore, windowAfter);
        Assert.Equal(before, after);
        Assert.NotEqual(before.Background, before.Foreground);
    }

    [AvaloniaFact]
    public void WindowTheme_FollowsTheSystemAgain_AfterTheChoiceOfTheSystem()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);
        Application app = Application.Current ?? throw new InvalidOperationException("The headless app is not running.");
        ThemeVariant? variant = app.RequestedThemeVariant;
        window.Show();
        try
        {
            app.RequestedThemeVariant = ThemeVariant.Light;
            ChooseWindowTheme(window, "Dark");
            ThemeVariant chosen = window.ActualThemeVariant;
            ChooseWindowTheme(window, "System");
            ThemeVariant system = window.ActualThemeVariant;
            app.RequestedThemeVariant = ThemeVariant.Dark;
            ThemeVariant changedSystem = window.ActualThemeVariant;
            window.Close();

            Assert.Equal([ThemeVariant.Dark, ThemeVariant.Light, ThemeVariant.Dark], [chosen, system, changedSystem]);
        }
        finally
        {
            app.RequestedThemeVariant = variant;
        }
    }

    [AvaloniaFact]
    public void Preview_IsPaleOnlyWhileItShowsTheLastGoodRender()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        ContentControl preview = window.GetLogicalDescendants().OfType<PreviewScope>().Single().GetLogicalAncestors().OfType<ContentControl>().First();
        double good = preview.Opacity;
        _ = view.Write("Views/Main.axaml", "<Broken");
        Press(window, Key.F5, RawInputModifiers.None);
        double broken = preview.Opacity;
        _ = view.Write("Views/Main.axaml", TextBlockXaml);
        Press(window, Key.F5, RawInputModifiers.None);
        double repaired = preview.Opacity;
        window.Close();

        Assert.Equal((1.0, 1.0), (good, repaired));
        Assert.InRange(broken, 0.1, 0.5);
    }

    [AvaloniaFact]
    public void FileList_KeyDown_ContinuesAfterAFileThatDoesNotLoad()
    {
        using TempDir view = new();
        _ = view.Write("Views/Next.axaml", "<Broken");
        _ = view.Write("Views/Second.axaml", TextBlockXaml);
        object? selected = null;
        bool isMarked = false;
        WithTheme(() =>
        {
            PreviewWindow window = CreateWindow(view);
            window.Show();
            Dispatcher.UIThread.RunJobs();
            ListBox list = window.GetLogicalDescendants().OfType<ListBox>().Single();
            _ = list.ContainerFromIndex(list.SelectedIndex)!.Focus();
            Press(window, Key.Down, RawInputModifiers.None);
            isMarked = list.GetVisualDescendants().OfType<FileRow>().Single(row => row.Entry.Title == "Next").HasError;
            Press(window, Key.Down, RawInputModifiers.None);
            selected = list.SelectedItem;
            window.Close();
        });

        Assert.True(isMarked);
        Assert.Equal("Second", NameOf(selected));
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
    [InlineData(720)]
    [InlineData(1280)]
    public void Toolbar_ShowsTheZoomNextToTheSize_AndThePinNextToTheSettings(double width)
    {
        using TempDir view = new();

        ToolbarBounds toolbar = MeasureToolbar(view, width, "Phone", isSidebarCollapsed: width < 800);

        Assert.InRange(toolbar.Zoom.Left, toolbar.Switches[1].Right, toolbar.StayOnTop.Left);
        Assert.InRange(toolbar.Zoom.Right, 0, toolbar.StayOnTop.Left);
        Assert.InRange(toolbar.StayOnTop.Right, 0, toolbar.Settings.Left);
    }

    [AvaloniaFact]
    public void StatusBar_ShowsTheStatus_TheFile_TheBadge_AndTheAvaloniaVersion()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);

        string outputDirectory = Path.GetDirectoryName(typeof(PreviewWindowTests).Assembly.Location)!;
        TextBlock avalonia = window.GetLogicalDescendants().OfType<TextBlock>().Single(text => text.Text?.StartsWith("Avalonia ", StringComparison.Ordinal) == true);
        Panel statusBar = Assert.IsType<Panel>(avalonia.Parent, exactMatch: false);
        Border badge = statusBar.Children.OfType<Border>().Single(border => border.Child is TextBlock { Text: "No DataContext" });
        TextBlock[] texts = [.. statusBar.Children.OfType<TextBlock>().Where(text => text != avalonia)];

        Assert.StartsWith("Rendered", texts[0].Text, StringComparison.Ordinal);
        Assert.Equal(Path.Combine("Views", "Main.axaml"), texts[1].Text);
        Assert.Equal($"Output: {outputDirectory}", ToolTip.GetTip(avalonia));
        Assert.Equal(ChromeStyle.PillCornerRadius, badge.CornerRadius.TopLeft);
    }

    private static string? NameOf(object? row) => row is FileListEntry entry ? entry.Title : $"[{row}]";

    private static void WithTheme(Action action)
    {
        Application app = Application.Current ?? throw new InvalidOperationException("The headless app is not running.");
        FluentTheme theme = [];
        app.Styles.Add(theme);
        try
        {
            action();
        }
        finally
        {
            _ = app.Styles.Remove(theme);
        }
    }

    [AvaloniaFact]
    public void Inspect_ShowsTheClickedElement_AndKeepsItAfterASave()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view, xaml: InspectedXaml.Replace("MARGIN", "4", StringComparison.Ordinal));
        window.Show();
        Dispatcher.UIThread.RunJobs();
        InspectPanel panel = window.GetLogicalDescendants().OfType<InspectPanel>().Single();
        InspectOutline outline = window.GetLogicalDescendants().OfType<InspectOutline>().Single();
        List<string> events = [];
        WatchPointer(ElementIn(window), events);

        Press(window, Key.I, RawInputModifiers.Control);
        Click(window, ElementIn(window));
        Click(window, ElementIn(window));
        IReadOnlyList<string> shown = TextsOf(panel);
        Rect? frame = outline.Frame;
        _ = view.Write("Views/Main.axaml", InspectedXaml.Replace("MARGIN", "9", StringComparison.Ordinal));
        Press(window, Key.F5, RawInputModifiers.None);
        IReadOnlyList<string> shownAfterSave = TextsOf(panel);
        Press(window, Key.Escape, RawInputModifiers.None);
        bool isShownAfterEscape = panel.IsVisible;
        window.Close();

        Assert.Empty(events);
        Assert.Contains("Border #save", shown);
        Assert.Contains("4", shown);
        _ = Assert.NotNull(frame);
        Assert.Contains("9", shownAfterSave);
        Assert.False(isShownAfterEscape);
    }

    [AvaloniaFact]
    public void Inspect_ShowsTheColorOfABrushNextToItsValue()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view, xaml: InspectedXaml.Replace("MARGIN", "4", StringComparison.Ordinal));
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Press(window, Key.I, RawInputModifiers.Control);
        Click(window, ElementIn(window));
        InspectPanel panel = window.GetLogicalDescendants().OfType<InspectPanel>().Single();
        Border swatch = panel.GetLogicalDescendants().OfType<Border>().Single(border => border.Name == InspectPanel.SwatchName);
        bool hasColor = swatch.GetLogicalDescendants().OfType<Border>().Any(border => border.Background is ISolidColorBrush { Color: var color } && color == Colors.Red);
        IReadOnlyList<string> texts = [.. swatch.Parent!.GetLogicalChildren().OfType<TextBlock>().Select(text => text.Text ?? string.Empty)];
        window.Close();

        Assert.True(hasColor);
        Assert.Equal(["Background", "#FF0000"], texts);
    }

    [AvaloniaFact]
    public void Inspect_ShowsAFrameAroundTheElementBelowThePointer()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view, xaml: InspectedXaml.Replace("MARGIN", "4", StringComparison.Ordinal));
        window.Show();
        Dispatcher.UIThread.RunJobs();
        InspectOutline outline = window.GetLogicalDescendants().OfType<InspectOutline>().Single();
        Border element = ElementIn(window);
        Point point = Assert.NotNull(element.TranslatePoint(new Point(10, 10), window));

        window.MouseMove(point);
        Rect? whenOff = outline.HoverFrame;
        Press(window, Key.I, RawInputModifiers.Control);
        Rect? overTheElement = outline.HoverFrame;
        _ = view.Write("Views/Main.axaml", InspectedXaml.Replace("MARGIN", "9", StringComparison.Ordinal));
        Press(window, Key.F5, RawInputModifiers.None);
        Rect? afterASave = outline.HoverFrame;
        window.MouseMove(default);
        Dispatcher.UIThread.RunJobs();
        Rect? outside = outline.HoverFrame;
        Click(window, ElementIn(window));
        Rect? overTheSelection = outline.HoverFrame;
        Rect? selection = outline.Frame;
        Press(window, Key.I, RawInputModifiers.Control);
        window.Close();

        Assert.Null(whenOff);
        Rect frame = Assert.NotNull(overTheElement);
        Assert.Equal(new Size(100, 40), frame.Size);
        Assert.Equal(frame.Translate(new Vector(5, 5)), afterASave);
        Assert.Null(outside);
        Assert.Null(overTheSelection);
        Assert.Equal(afterASave, selection);
        Assert.Null(outline.Frame);
        Assert.Null(outline.HoverFrame);
    }

    [AvaloniaFact]
    public void Inspect_AfterASaveOfTheElement_AndASaveOfItsSibling_KeepsTheElement()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view, xaml: Xaml(margin: 4, siblingWidth: 50));
        window.Show();
        Dispatcher.UIThread.RunJobs();
        InspectPanel panel = window.GetLogicalDescendants().OfType<InspectPanel>().Single();

        Press(window, Key.I, RawInputModifiers.Control);
        Click(window, window.GetLogicalDescendants().OfType<Border>().Single(border => border.Width is 100));
        bool[] isShown = [panel.IsVisible, IsShownAfter(Xaml(margin: 9, siblingWidth: 50)), IsShownAfter(Xaml(margin: 9, siblingWidth: 60))];
        window.Close();

        Assert.Equal([true, true, true], isShown);

        bool IsShownAfter(string xaml)
        {
            _ = view.Write("Views/Main.axaml", xaml);
            Press(window, Key.F5, RawInputModifiers.None);
            return panel.IsVisible;
        }

        static string Xaml(int margin, int siblingWidth) => $"""
            <Canvas xmlns="https://github.com/avaloniaui">
              <Border Width="100" Height="40" Margin="{margin}" Background="Red" />
              <Border Width="{siblingWidth}" Height="40" Canvas.Left="200" Background="Blue" />
            </Canvas>
            """;
    }

    [AvaloniaFact]
    public void Lists_HaveANameForScreenReaders()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);

        Control[] inputs = [.. window.GetLogicalDescendants().OfType<Control>()
            .Where(control => control is ComboBox or NumericUpDown or ListBox or TextBox && control.TemplatedParent is null)];

        Assert.NotEmpty(inputs);
        Assert.All(inputs, input => Assert.False(string.IsNullOrEmpty(AutomationProperties.GetName(input)), input.GetType().Name));
    }

    [AvaloniaFact]
    public void Inspect_Off_AClickGoesToTheView()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view, xaml: InspectedXaml.Replace("MARGIN", "4", StringComparison.Ordinal));
        window.Show();
        Dispatcher.UIThread.RunJobs();
        List<string> events = [];
        WatchPointer(ElementIn(window), events);

        Click(window, ElementIn(window));
        bool isPanelShown = window.GetLogicalDescendants().OfType<InspectPanel>().Single().IsVisible;
        window.Close();

        Assert.Equal(["Pressed", "Released", "Tapped"], events);
        Assert.False(isPanelShown);
    }

    [AvaloniaFact]
    public void Build_ShowsInTheStatusBar_AndTheUserCanCancelIt()
    {
        using TempDir view = new();
        FakeLauncherLink launcher = new();
        PreviewWindow window = CreateWindow(view, launcher: launcher);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Button cancel = ButtonOf(window, "Cancel the build");
        bool isShownBefore = cancel.IsVisible;
        HostMessage[] sentBefore = [.. launcher.Sent];

        launcher.Receive(new HostMessage(HostMessageKind.BuildStarted));
        bool isShown = cancel.IsVisible;
        bool hasStatus = window.GetLogicalDescendants().OfType<TextBlock>().Any(text => text.Text == "Building");
        cancel.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.Close();

        Assert.False(isShownBefore);
        Assert.Equal([new HostMessage(HostMessageKind.Shown)], sentBefore);
        Assert.True(isShown);
        Assert.True(hasStatus);
        Assert.Equal(HostMessageKind.CancelBuild, launcher.Sent[^1].Kind);
    }

    private static void WatchPointer(Control control, List<string> events)
    {
        control.AddHandler(InputElement.PointerPressedEvent, (_, _) => events.Add("Pressed"), RoutingStrategies.Bubble, handledEventsToo: false);
        control.AddHandler(InputElement.PointerReleasedEvent, (_, _) => events.Add("Released"), RoutingStrategies.Bubble, handledEventsToo: false);
        control.Tapped += (_, _) => events.Add("Tapped");
        control.DoubleTapped += (_, _) => events.Add("DoubleTapped");
    }

    [AvaloniaFact]
    public void Settings_ChangesTheWindowAtOnce_AndAStartupValueStartsANewHost()
    {
        using TempDir view = new();
        FakeLauncherLink launcher = new();
        string settingsFile = Path.Combine(view.Path, "settings.json");
        PreviewWindow window = CreateWindow(view, settingsFile, launcher: launcher, handOffFile: Path.Combine(view.Path, "hand-off.json"));
        window.Show();
        Dispatcher.UIThread.RunJobs();
        SettingsPanel panel = window.GetLogicalDescendants().OfType<SettingsPanel>().Single();

        Press(window, Key.OemComma, RawInputModifiers.Control);
        bool isShown = panel.IsVisible;
        panel.GetLogicalDescendants().OfType<RadioButton>().Single(choice => choice.Content is "Dark").IsChecked = true;
        ThemeVariant? variant = window.RequestedThemeVariant;
        bool isHandedOffForTheTheme = IsHandedOff();
        panel.GetLogicalDescendants().OfType<ToggleButton>().First(button => button is not RadioButton).IsChecked = true;
        bool isHandedOffForTheStartup = IsHandedOff();
        launcher.Receive(new HostMessage(HostMessageKind.Prepare));
        Settings atTheRestart = Settings.Load(settingsFile);
        bool isEnabledDuringTheStart = panel.IsEnabled;
        window.Close();

        Assert.True(isShown);
        Assert.Equal(ThemeVariant.Dark, variant);
        Assert.False(isHandedOffForTheTheme);
        Assert.True(isHandedOffForTheStartup);
        Assert.Equal((PreviewTheme.Dark, true, true), (atTheRestart.WindowTheme, atTheRestart.RunAppStartup, atTheRestart.IsSettingsOpen));
        Assert.False(isEnabledDuringTheStart);
        Assert.False(Settings.Load(settingsFile).IsSettingsOpen);

        bool IsHandedOff() => launcher.Sent.Any(message => message.Kind == HostMessageKind.HandOff);
    }

    [AvaloniaFact]
    public void Settings_AChangeInOneWindow_KeepsTheThemeThatAnotherWindowSaved()
    {
        using TempDir view = new();
        string settingsFile = view.Write("settings.json", """{ "WindowTheme": "Light" }""");
        PreviewWindow window = CreateWindow(view, settingsFile);
        window.Show();
        Press(window, Key.OemComma, RawInputModifiers.Control);
        (Settings.Load(settingsFile) with { WindowTheme = PreviewTheme.Dark }).Save(settingsFile);

        window.GetLogicalDescendants().OfType<SettingsPanel>().Single()
            .GetLogicalDescendants().OfType<ToggleButton>().First(button => button is not RadioButton).IsChecked = true;
        window.Close();

        Settings saved = Settings.Load(settingsFile);
        Assert.Equal((PreviewTheme.Dark, true), (saved.WindowTheme, saved.RunAppStartup));
    }

    [AvaloniaFact]
    public void Settings_EachChoiceOfTheTheme_ChangesTheWindow()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view);
        window.Show();
        Press(window, Key.OemComma, RawInputModifiers.Control);
        RadioButton[] choices = [.. window.GetLogicalDescendants().OfType<SettingsPanel>().Single().GetLogicalDescendants().OfType<RadioButton>()];

        List<string> shown = [];
        foreach (string name in new[] { "Light", "Dark", "System", "Dark", "Light", "System" })
        {
            Click(window, choices.Single(choice => Equals(choice.Content, name)), new Point(2, 2));
            shown.Add($"{window.RequestedThemeVariant} {string.Join(',', choices.Where(choice => choice.IsChecked == true).Select(choice => choice.Content))}");
        }

        window.Close();

        Assert.Equal(["Light Light", "Dark Dark", "Default System", "Dark Dark", "Light Light", "Default System"], shown);
    }

    [AvaloniaFact]
    public void Settings_AndTheInspectedElement_HaveTheSamePlace()
    {
        using TempDir view = new();
        PreviewWindow window = CreateWindow(view, xaml: InspectedXaml.Replace("MARGIN", "4", StringComparison.Ordinal));
        window.Show();
        Dispatcher.UIThread.RunJobs();
        SettingsPanel settings = window.GetLogicalDescendants().OfType<SettingsPanel>().Single();
        InspectPanel inspect = window.GetLogicalDescendants().OfType<InspectPanel>().Single();
        ToggleButton button = Assert.IsType<ToggleButton>(ButtonOf(window, "Settings"));

        Press(window, Key.I, RawInputModifiers.Control);
        Press(window, Key.OemComma, RawInputModifiers.Control);
        (bool, bool, bool?) opened = (settings.IsVisible, inspect.IsVisible, button.IsChecked);
        Click(window, ElementIn(window));
        (bool, bool, bool?) selected = (settings.IsVisible, inspect.IsVisible, button.IsChecked);
        Press(window, Key.OemComma, RawInputModifiers.Control);
        (bool, bool, bool?) openedAgain = (settings.IsVisible, inspect.IsVisible, button.IsChecked);
        Press(window, Key.Escape, RawInputModifiers.None);
        (bool, bool, bool?) escaped = (settings.IsVisible, inspect.IsVisible, button.IsChecked);
        window.Close();

        Assert.Equal((true, false, true), opened);
        Assert.Equal((false, true, false), selected);
        Assert.Equal((true, false, true), openedAgain);
        Assert.Equal((false, false, false), escaped);
    }

    private static Border ElementIn(Window window) => window.GetLogicalDescendants().OfType<Border>().Single(border => border.Name == "save");

    private static IReadOnlyList<string> TextsOf(InspectPanel panel) =>
        [.. panel.GetLogicalDescendants().OfType<TextBlock>().Where(text => text.IsVisible).Select(text => text.Text ?? string.Empty)];

    private static void Click(Window window, Control control) => Click(window, control, new Point(10, 10));

    private static void Click(Window window, Control control, Point place)
    {
        Point point = control.TranslatePoint(place, window) ?? throw new InvalidOperationException("The control is not in the window.");
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void ChooseWindowTheme(Window window, string name) =>
        window.GetLogicalDescendants().OfType<SettingsPanel>().Single()
            .GetLogicalDescendants().OfType<RadioButton>().Single(choice => choice.Content is string text && text == name).IsChecked = true;

    private static Color ColorOf(object? brush) => Assert.IsType<ISolidColorBrush>(brush, exactMatch: false).Color;

    private static PreviewWindow CreateWindow(
        TempDir view, string? settingsFile = null, string xaml = TextBlockXaml, ILauncherLink? launcher = null, string? handOffFile = null)
    {
        string file = view.Write("Views/Main.axaml", xaml);
        HostOptions options = new(file, view.Path, "AxView.Tests", null, "Loader.dll", null, handOffFile) { SettingsFile = settingsFile };
        ProjectSet projects = ProjectSet.Load(options);
        AppStyles appStyles = new(AppStylesCopy.None, () => AppStylesCopy.None, projects.CreateRenderers(DesignServices.None));
        return new PreviewWindow(options, projects, [], DesignServices.None, appStyles, launcher);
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
                window.GetLogicalDescendants().OfType<ZoomSwitch>().Single(),
            ];
            PreviewStage stage = window.GetLogicalDescendants().OfType<PreviewStage>().Single();
            ToolbarBounds bounds = new(
                [.. switches.Select(control => BoundsIn(window, control))],
                BoundsIn(window, ButtonOf(window, "Settings")),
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

    private sealed record ToolbarBounds(IReadOnlyList<Rect> Switches, Rect Settings, double PreviewTop, Rect Zoom, Rect StayOnTop);
}
