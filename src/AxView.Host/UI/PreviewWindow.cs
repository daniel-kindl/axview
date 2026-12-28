using System.Diagnostics.CodeAnalysis;

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

using AxView.Chrome;
using AxView.Host.Rendering;
using AxView.Host.Startup;
using AxView.Protocol;

namespace AxView.Host.UI;

/// <summary>
/// Lists the project's AXAML files and shows the selected one. Reloads it on save.
/// Keeps the last good render when a load fails.
/// </summary>
/// <remarks>
/// The <see cref="PreviewWindowModel"/> owns the state. The window keeps the layout, and shows the model after each change.
/// </remarks>
[SuppressMessage("Design", "CA1001", Justification = "OnClosed disposes the model. A window has no Dispose.")]
internal sealed class PreviewWindow : Window
{
    private const double SidebarWidth = 240;
    private const double BarHeight = 40;
    private const double SplitterWidth = 7;
    private const double BuildBarHeight = 3;

    // The error is more important than the old picture.
    private const double LastGoodRenderOpacity = 0.4;

    private readonly HostOptions options;
    private readonly PreviewWindowModel model;
    private readonly ContentControl host = new();
    private readonly PreviewScope scope;
    private readonly PreviewStage stage;
    private readonly ErrorPanel errorPanel = new();
    private readonly TextBlock status;
    private readonly TextBlock location;
    private readonly ProgressBar buildBar = new()
    {
        IsIndeterminate = true,
        IsVisible = false,
        Height = BuildBarHeight,
        MinHeight = BuildBarHeight,
        VerticalAlignment = VerticalAlignment.Top,
    };

    private readonly Button cancelBuildButton = ChromeControls.CreateIconButton(ChromeIcon.Close, "Cancel the build");
    private readonly Border noDataContextBadge;
    private readonly TextBox filter;
    private readonly ListBox fileList;
    private readonly ThemeSwitch themeSwitch;
    private readonly PreviewSizeSwitch sizeSwitch;
    private readonly ZoomSwitch zoomSwitch;
    private readonly ThemeVariantScope systemTheme;
    private readonly ToggleButton stayOnTopButton = ChromeControls.CreateIconToggle(ChromeIcon.Pin, "Stay on top");
    private readonly ToggleButton inspectButton = ChromeControls.CreateIconToggle(ChromeIcon.Inspect, "Inspect");
    private readonly InspectOutline inspectOutline = new();
    private readonly InspectPanel inspectPanel;
    private readonly SettingsPanel settingsPanel = new(AboutInfo.Read(typeof(AboutInfo).Assembly));
    private readonly ToggleButton settingsButton = ChromeControls.CreateIconToggle(ChromeIcon.Settings, "Settings");
    private readonly PreviewInspector inspector;
    private readonly ViewModelSwitch viewModelSwitch;
    private readonly StackPanel expandSidebarGroup;
    private readonly Control sidebar;
    private readonly GridSplitter splitter = new()
    {
        // The splitter lies over the border of the sidebar. It needs no space of its own.
        Width = SplitterWidth,
        Margin = new Thickness(-(SplitterWidth - 1) / 2, 0),
        ZIndex = 1,
        Background = Brushes.Transparent,
        ResizeDirection = GridResizeDirection.Columns,
    };
    private readonly ColumnDefinition sidebarColumn = new(SidebarWidth, GridUnitType.Pixel);
    private GridLength expandedSidebarWidth = new(SidebarWidth);
    private bool isSidebarCollapsed;
    private PreviewTheme windowTheme;
    private IReadOnlyList<FileListEntry> shownEntries = [];
    private readonly WindowPlacementTracker? placementTracker;

    public PreviewWindow(HostOptions options, ProjectSet projects, IReadOnlyList<string> notes, DesignServices services, AppStyles appStyles, ILauncherLink? launcher = null)
    {
        this.options = options;
        model = new PreviewWindowModel(options, projects, services, appStyles, AddWindowState, Shutdown, launcher);
        scope = new PreviewScope(model.Styles);

        // The preview of an app without a theme variant follows the system, not the look of the AxView window.
        systemTheme = new ThemeVariantScope { Child = scope };
        host.Content = systemTheme;
        stage = new PreviewStage(host);
        inspectPanel = new InspectPanel(() => inspector!.Clear());
        inspector = new PreviewInspector(stage, scope, inspectOutline, inspectPanel);
        inspectButton.IsCheckedChanged += (_, _) => inspector.IsOn = inspectButton.IsChecked == true;

        // The next rebuild must not take the focus either.
        ShowActivated = !options.ShowsInactive;
        model.IsInactive = options.ShowsInactive;
        Icon = AppIcon.Get();
        Width = 1280;
        Height = 800;
        Resources.MergedDictionaries.Add(ChromeStyle.CreateResources());
        ChromeStyle.SetBrush(this, BackgroundProperty, ChromeStyle.WindowBrushKey);
        Settings settings = model.Settings;
        ShowWindowTheme(settings.WindowTheme);
        if (settings.Window is not null)
        {
            WindowPlacementTracker.Apply(this, settings.Window);
        }

        // Without a settings file, the window has no placement to keep.
        placementTracker = options.SettingsFile is null ? null : new WindowPlacementTracker(this);
        themeSwitch = new ThemeSwitch(scope) { SelectedItem = settings.Theme };
        sizeSwitch = new PreviewSizeSwitch(stage) { Size = settings.Size };
        zoomSwitch = new ZoomSwitch(stage) { Percent = settings.Zoom };
        stayOnTopButton.IsCheckedChanged += (_, _) => Topmost = stayOnTopButton.IsChecked == true;
        stayOnTopButton.IsChecked = settings.IsStayOnTop;
        viewModelSwitch = new ViewModelSwitch(model.ViewModelTypes);
        viewModelSwitch.SelectionChanged += (_, _) => model.SelectViewModel(viewModelSwitch.SelectedType);

        status = new TextBlock { FontWeight = FontWeight.Medium };
        ToolTip.SetTip(status, string.Join(Environment.NewLine, notes));
        location = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
        ChromeStyle.SetBrush(location, TextBlock.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
        TextBlock noDataContextText = new() { Text = "No DataContext", FontSize = ChromeStyle.FontSizeSmall };
        ChromeStyle.SetBrush(noDataContextText, TextBlock.ForegroundProperty, ChromeStyle.StatusForegroundBrushKey);
        noDataContextBadge = new Border
        {
            IsVisible = false,
            Padding = new Thickness(ChromeStyle.SpacingMedium, 1),
            VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(ChromeStyle.PillCornerRadius),
            Child = noDataContextText,
        };
        ChromeStyle.SetBrush(noDataContextBadge, Border.BackgroundProperty, ChromeStyle.WarningBrushKey);
        ToolTip.SetTip(noDataContextBadge, "Select a ViewModel, set Design.DataContext, or make x:DataType creatable. See AxViewDesign.CreateServices.");

        PathIcon searchIcon = ChromeControls.CreateIcon(ChromeIcon.Search);
        searchIcon.Margin = new Thickness(ChromeStyle.SpacingMedium, 0, ChromeStyle.SpacingSmall, 0);
        ChromeStyle.SetBrush(searchIcon, PathIcon.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
        filter = new TextBox
        {
            Watermark = "Filter",
            Margin = new Thickness(ChromeStyle.SpacingMedium, 0, ChromeStyle.SpacingMedium, ChromeStyle.SpacingMedium),
            InnerLeftContent = searchIcon,
        };
        AutomationProperties.SetName(filter, "Filter");
        filter.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
            {
                model.SetFilter(filter.Text ?? string.Empty);
            }
        };

        fileList = new ListBox
        {
            ItemTemplate = new FuncDataTemplate<object>((row, _) => CreateRow(row)),
            BorderThickness = default,
            Styles = { FileRow.CreateSelectionStyles() },
        };

        AutomationProperties.SetName(fileList, "Files");

        // The keyboard and the pointer skip a disabled row. A folder is not an item to show.
        fileList.ContainerPrepared += (_, e) => e.Container.IsEnabled = fileList.Items[e.Index] is FileListEntry;

        // A long name trims. It does not scroll the list to the side.
        ScrollViewer.SetHorizontalScrollBarVisibility(fileList, ScrollBarVisibility.Disabled);
        fileList.SelectionChanged += (_, _) =>
        {
            if (fileList.SelectedItem is FileListEntry entry)
            {
                model.Select(entry);
            }
        };

        Button expandSidebarButton = CreateSidebarButton("Expand the sidebar", -90);
        expandSidebarButton.Click += (_, _) => SetSidebarCollapsed(false);
        expandSidebarGroup = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children = { expandSidebarButton },
        };
        sidebar = BuildSidebar();
        Control previewArea = BuildPreviewArea();
        Border statusBar = BuildStatusBar();
        DockPanel.SetDock(statusBar, Dock.Bottom);

        Grid body = new()
        {
            ColumnDefinitions = { sidebarColumn, new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
        };
        body.Children.Add(sidebar);
        Grid.SetColumn(splitter, 1);
        body.Children.Add(splitter);
        Grid.SetColumn(previewArea, 2);
        body.Children.Add(previewArea);
        Grid.SetColumn(inspectPanel, 3);
        body.Children.Add(inspectPanel);
        Grid.SetColumn(settingsPanel, 3);
        body.Children.Add(settingsPanel);

        Content = new DockPanel { Children = { statusBar, body } };
        SetSidebarCollapsed(settings.IsSidebarCollapsed);
        settingsButton.IsChecked = settings.IsSettingsOpen;

        if (Application.Current is Application app)
        {
            app.ActualThemeVariantChanged += OnSystemThemeChanged;
        }

        // The window has its place and its first picture after the jobs of the layout. The previous window can close then.
        Opened += (_, _) => Dispatcher.UIThread.Post(
            () => launcher?.Send(new HostMessage(HostMessageKind.Shown)), DispatcherPriority.Background);

        // The user can add files while the window is open.
        Activated += (_, _) =>
        {
            model.IsInactive = false;
            model.RefreshCatalog();
        };
        Deactivated += (_, _) => model.IsInactive = true;
        model.Changed += (_, _) => ShowModel();
        ShowModel();
    }

    // The preview and the controls of the window get the keys first. Thus a shortcut of the view keeps its effect.
    // An error of a command goes to the dispatcher, as an error of a button click does.
    protected override async void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && e.Key == Key.Escape && inspector.HasSelection)
        {
            e.Handled = true;
            inspector.Clear();
        }

        if (!e.Handled && e.Key == Key.Escape && settingsPanel.IsVisible)
        {
            e.Handled = true;
            settingsPanel.IsVisible = false;
        }

        if (!e.Handled && PreviewShortcuts.Find(e.Key, e.KeyModifiers, CommandKey.Modifiers) is PreviewCommand command)
        {
            e.Handled = true;
            await RunAsync(command);
        }
    }

    // Save before the window closes. A closed window has no position.
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (!e.Cancel)
        {
            // Only a restart of the host opens the settings again.
            settingsPanel.IsVisible = false;
            model.SaveSettings();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        if (Application.Current is Application app)
        {
            app.ActualThemeVariantChanged -= OnSystemThemeChanged;
        }

        model.Dispose();
        base.OnClosed(e);
    }

    private static void Shutdown(int exitCode)
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown(exitCode);
        }
    }

    // The chevron of the collapse icon points down. The angle turns it to the side.
    private static Button CreateSidebarButton(string tip, double angle)
    {
        Button button = ChromeControls.CreateIconButton(ChromeIcon.Collapse, tip);
        if (button.Content is PathIcon pathIcon)
        {
            pathIcon.RenderTransform = new RotateTransform(angle);
        }

        return button;
    }

    // The icon tells what the control changes. The margin is the space between two rows of groups.
    private static StackPanel ToolbarGroup(ChromeIcon icon, string tip, Control control)
    {
        AutomationProperties.SetName(control, tip);
        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = ChromeStyle.SpacingExtraSmall,
            Margin = new Thickness(0, 0, ChromeStyle.SpacingMedium, 0),
            Children = { ToolbarIcon(icon, tip), control },
        };
    }

    private Control CreateRow(object? row)
    {
        if (row is FileListEntry entry)
        {
            return new FileRow(entry) { HasError = model.HasFailed(entry) };
        }

        TextBlock folder = new()
        {
            Text = row as string,
            FontSize = ChromeStyle.FontSizeNormal,
            Margin = new Thickness(ChromeStyle.SpacingLarge, ChromeStyle.SpacingLarge, ChromeStyle.SpacingMedium, ChromeStyle.SpacingSmall),
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        ChromeStyle.SetBrush(folder, TextBlock.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
        return folder;
    }

    // The entries have the order of their folders. The name of a folder comes before its first entry.
    private static List<object> RowsOf(IReadOnlyList<FileListEntry> entries)
    {
        List<object> rows = [];
        string folder = string.Empty;
        foreach (FileListEntry entry in entries)
        {
            if (entry.Folder != folder)
            {
                folder = entry.Folder;
                rows.Add(folder);
            }

            rows.Add(entry);
        }

        return rows;
    }

    private static PathIcon ToolbarIcon(ChromeIcon icon, string tip)
    {
        PathIcon label = ChromeControls.CreateIcon(icon);
        label.VerticalAlignment = VerticalAlignment.Center;
        ToolTip.SetTip(label, tip);
        ChromeStyle.SetBrush(label, PathIcon.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
        return label;
    }

    private Border BuildStatusBar()
    {
        TextBlock avalonia = new() { Text = $"Avalonia {AboutInfo.Read(typeof(AboutInfo).Assembly).AvaloniaVersion}" };
        ChromeStyle.SetBrush(avalonia, TextBlock.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
        ToolTip.SetTip(avalonia, $"Output: {model.OutputDirectory}");
        foreach (Control right in new Control[] { avalonia, noDataContextBadge })
        {
            DockPanel.SetDock(right, Dock.Right);
            right.Margin = new Thickness(ChromeStyle.SpacingLarge, 0, 0, 0);
        }

        foreach (Control text in new Control[] { status, location, avalonia })
        {
            text.VerticalAlignment = VerticalAlignment.Center;
        }

        location.Margin = new Thickness(ChromeStyle.SpacingLarge, 0, 0, 0);
        cancelBuildButton.Click += (_, _) => model.CancelBuild();
        ChromeStyle.SetBrush(buildBar, TemplatedControl.ForegroundProperty, ChromeStyle.AccentBrushKey);
        Border statusBar = new()
        {
            Height = ChromeControlStyles.ControlHeight,
            Padding = new Thickness(ChromeStyle.SpacingLarge, 0),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Child = new DockPanel { Children = { avalonia, noDataContextBadge, status, cancelBuildButton, location } },
        };
        ChromeControlStyles.Apply(statusBar);
        _ = statusBar.SetValue(TextElement.FontSizeProperty, ChromeStyle.FontSizeNormal);
        ChromeStyle.SetBrush(statusBar, Border.BorderBrushProperty, ChromeStyle.BorderBrushKey);
        return statusBar;
    }

    private Border BuildSidebar()
    {
        TextBlock projectName = new()
        {
            Text = Path.GetFileName(options.ProjectDirectory.TrimEnd(Path.DirectorySeparatorChar)),
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        ToolTip.SetTip(projectName, options.ProjectDirectory);
        Button openButton = ChromeControls.CreateIconButton(ChromeIcon.Open, "Open an AXAML file");
        openButton.Click += async (_, _) => await OpenAsync();
        Button collapseButton = CreateSidebarButton("Collapse the sidebar", 90);
        collapseButton.Click += (_, _) => SetSidebarCollapsed(true);
        StackPanel buttons = new() { Orientation = Orientation.Horizontal, Children = { openButton, collapseButton } };
        DockPanel.SetDock(buttons, Dock.Right);
        DockPanel header = new()
        {
            Height = BarHeight,
            Margin = new Thickness(ChromeStyle.SpacingLarge, 0, ChromeStyle.SpacingSmall, 0),
            Children = { buttons, projectName },
        };

        DockPanel.SetDock(header, Dock.Top);
        DockPanel.SetDock(filter, Dock.Top);
        Border border = new()
        {
            Child = new DockPanel { Children = { header, filter, fileList } },
            BorderThickness = new Thickness(0, 0, 1, 0),
        };
        ChromeControlStyles.Apply(border);
        ChromeStyle.SetBrush(border, Border.BorderBrushProperty, ChromeStyle.BorderBrushKey);
        return border;
    }

    private DockPanel BuildPreviewArea()
    {
        settingsButton.IsCheckedChanged += (_, _) => ShowSettings(settingsButton.IsChecked == true);
        settingsPanel.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty)
            {
                settingsButton.IsChecked = settingsPanel.IsVisible;
            }
        };
        inspectPanel.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty && inspectPanel.IsVisible)
            {
                settingsPanel.IsVisible = false;
            }
        };
        settingsPanel.Changed += (_, change) => OnSettingsChanged(change);
        Button themeButton = ChromeControls.CreateIconButton(ChromeIcon.Look, "Light or dark window");
        themeButton.Click += (_, _) => ChangeWindowTheme();
        StackPanel windowButtons = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = ChromeStyle.SpacingExtraSmall,
            VerticalAlignment = VerticalAlignment.Top,
            Children = { inspectButton, stayOnTopButton, themeButton, settingsButton },
        };
        DockPanel.SetDock(windowButtons, Dock.Right);
        DockPanel.SetDock(expandSidebarGroup, Dock.Left);
        expandSidebarGroup.VerticalAlignment = VerticalAlignment.Top;

        Border toolbar = new()
        {
            MinHeight = BarHeight,
            Padding = new Thickness(ChromeStyle.SpacingMedium, (BarHeight - ChromeControlStyles.ControlHeight - 1) / 2),
            Child = new DockPanel
            {
                Children =
                {
                    windowButtons,
                    expandSidebarGroup,

                    // In a narrow window, a group goes to the next row. It does not go under the buttons.
                    new WrapPanel
                    {
                        Children =
                        {
                            ToolbarGroup(ChromeIcon.Theme, "Preview theme", themeSwitch),
                            ToolbarGroup(ChromeIcon.Size, "Preview size", sizeSwitch),
                            ToolbarGroup(ChromeIcon.Search, "Preview zoom", zoomSwitch),
                            ToolbarGroup(ChromeIcon.Data, "DataContext", viewModelSwitch),
                        },
                    },
                },
            },
            BorderThickness = new Thickness(0, 0, 0, 1),
        };
        ChromeControlStyles.Apply(toolbar);
        ChromeStyle.SetBrush(toolbar, Border.BorderBrushProperty, ChromeStyle.BorderBrushKey);
        DockPanel.SetDock(toolbar, Dock.Top);
        DockPanel.SetDock(errorPanel, Dock.Bottom);
        return new DockPanel { Children = { toolbar, errorPanel, new Panel { Children = { stage, inspectOutline, buildBar } } } };
    }

    // The variant of the system needs no choice of its own. Thus a second click makes the window follow the system again.
    private void ChangeWindowTheme()
    {
        bool isDark = ActualThemeVariant != ThemeVariant.Dark;
        bool isSystemDark = Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
        ShowWindowTheme(isDark == isSystemDark ? PreviewTheme.Default : isDark ? PreviewTheme.Dark : PreviewTheme.Light);
        settingsPanel.Show(model.LoadSettings() with { WindowTheme = windowTheme });
        model.SaveSettings(settings => settings with { WindowTheme = windowTheme });
    }

    private void OnSystemThemeChanged(object? sender, EventArgs e) => ShowWindowTheme(windowTheme);

    // Without a theme of its own, the window follows the system. The preview then needs no other variant.
    private void ShowWindowTheme(PreviewTheme theme)
    {
        windowTheme = theme;
        RequestedThemeVariant = ChromeStyle.VariantOf(theme);
        systemTheme.RequestedThemeVariant = theme == PreviewTheme.Default ? ThemeVariant.Default : Application.Current?.ActualThemeVariant;
    }

    private void OnSettingsChanged(Func<Settings, Settings> change)
    {
        ShowWindowTheme(settingsPanel.WindowTheme);
        model.SaveSettings(change);
        model.RestartForSettings();
    }

    // The two panels have the same place.
    private void ShowSettings(bool isShown)
    {
        if (isShown)
        {
            inspector.Clear();
            settingsPanel.Show(model.LoadSettings() with { WindowTheme = windowTheme });
        }

        settingsPanel.IsVisible = isShown;
    }

    // The model saves the settings. The window gives its placement and the state of its controls.
    // The values of the settings panel are not here: only a change of the user saves them. Another window can have newer ones.
    private Settings AddWindowState(Settings settings) =>
        placementTracker is null
            ? settings
            : settings with
            {
                Window = placementTracker.GetPlacement(),
                Theme = themeSwitch.SelectedItem is PreviewTheme theme ? theme : PreviewTheme.Default,
                Size = sizeSwitch.Size,
                Zoom = zoomSwitch.Percent,
                IsStayOnTop = Topmost,
                IsSidebarCollapsed = isSidebarCollapsed,
                IsSettingsOpen = settingsPanel.IsVisible,
            };

    private async Task RunAsync(PreviewCommand command)
    {
        switch (command)
        {
            case PreviewCommand.Reload:
                model.Reload();
                break;
            case PreviewCommand.Open:
                await OpenAsync();
                break;
            case PreviewCommand.Filter:
                SetSidebarCollapsed(false);
                _ = filter.Focus();
                filter.SelectAll();
                break;
            case PreviewCommand.ToggleSidebar:
                SetSidebarCollapsed(!isSidebarCollapsed);
                break;
            case PreviewCommand.ToggleStayOnTop:
                stayOnTopButton.IsChecked = !Topmost;
                break;
            case PreviewCommand.ToggleInspect:
                inspectButton.IsChecked = !inspector.IsOn;
                break;
            case PreviewCommand.ZoomIn:
                zoomSwitch.Step(1);
                break;
            case PreviewCommand.ZoomOut:
                zoomSwitch.Step(-1);
                break;
            case PreviewCommand.ResetZoom:
                zoomSwitch.Percent = Settings.DefaultZoom;
                break;
            case PreviewCommand.ShowSettings:
                settingsButton.IsChecked = !settingsPanel.IsVisible;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(command), command, "The command is not a defined value.");
        }
    }

    // The splitter changes the width of the sidebar. The expand gives back the last width.
    private void SetSidebarCollapsed(bool isCollapsed)
    {
        if (isCollapsed && !isSidebarCollapsed)
        {
            expandedSidebarWidth = sidebarColumn.Width;
        }

        isSidebarCollapsed = isCollapsed;
        sidebar.IsVisible = !isCollapsed;
        splitter.IsVisible = !isCollapsed;
        expandSidebarGroup.IsVisible = isCollapsed;
        sidebarColumn.Width = isCollapsed ? new GridLength(0) : expandedSidebarWidth;
    }

    private async Task OpenAsync()
    {
        IStorageFolder? start = await StorageProvider.TryGetFolderFromPathAsync(options.ProjectDirectory);
        IReadOnlyList<IStorageFile> picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open AXAML file",
            AllowMultiple = false,
            SuggestedStartLocation = start,
            FileTypeFilter = [new FilePickerFileType("AXAML") { Patterns = ["*.axaml"] }],
        });
        string? path = picked.Count == 1 ? picked[0].TryGetLocalPath() : null;
        if (path is not null)
        {
            model.Open(path);
        }
    }

    // A change of a selection calls the model again. The model ignores the selection of the shown item.
    private void ShowModel()
    {
        Title = model.Title;
        if (!ReferenceEquals(shownEntries, model.Entries))
        {
            shownEntries = model.Entries;
            fileList.ItemsSource = RowsOf(shownEntries);
        }

        fileList.SelectedItem = model.SelectedEntry;
        foreach (FileRow row in fileList.GetVisualDescendants().OfType<FileRow>())
        {
            row.HasError = model.HasFailed(row.Entry);
        }

        settingsPanel.IsEnabled = !model.IsReplaced;
        scope.Content = model.Content;
        noDataContextBadge.IsVisible = model.IsDataContextMissing;
        errorPanel.Show(model.Error, model.IsLastGoodRenderShown);
        host.Opacity = model.IsLastGoodRenderShown ? LastGoodRenderOpacity : 1;
        buildBar.IsVisible = model.IsBuilding;
        cancelBuildButton.IsVisible = model.IsBuilding;
        status.Text = model.IsBuilding ? "Building" : model.Status;
        ChromeStyle.SetBrush(
            status, TextBlock.ForegroundProperty, model.Error is null || model.IsBuilding ? ChromeStyle.TextBrushKey : ChromeStyle.ErrorBrushKey);
        inspector.ShowFile(Path.GetFileName(model.Location), isOtherItem: model.Location != location.Text);
        location.Text = model.Location;
        viewModelSwitch.IsEnabled = model.CanSelectViewModel;
        viewModelSwitch.SelectedTypeName = model.ViewModelName;
    }
}
