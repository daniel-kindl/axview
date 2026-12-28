using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

using AxView.Chrome;

namespace AxView.Picker;

/// <summary>The first page of the launcher: a button that opens a file, and the recent files.</summary>
internal sealed class StartPage : UserControl
{
    private const double PageWidth = 440;
    private const double HeaderIconSize = 34;

    private readonly TextBlock recentHeader;
    private readonly ListBox recentList;
    private readonly TextBlock message;
    private readonly Border messageCard;

    /// <summary>Creates the page.</summary>
    public StartPage()
    {
        // The accent class gives the primary button of the Fluent theme.
        Button openButton = new() { Content = "Open a file…", HorizontalAlignment = HorizontalAlignment.Left, Classes = { "accent" } };
        openButton.Click += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);

        recentList = new ListBox
        {
            ItemTemplate = new FuncDataTemplate<RecentFile>((file, _) => file is null ? null : new RecentFileItem(file, DateTime.Today)),
        };

        AutomationProperties.SetName(recentList, "Recent");
        recentList.ContainerPrepared += (_, e) => AutomationProperties.SetName(e.Container, (recentList.Items[e.Index] as RecentFile)?.Path);

        // A long folder trims at the start. It does not scroll the list to the side.
        ScrollViewer.SetHorizontalScrollBarVisibility(recentList, ScrollBarVisibility.Disabled);
        recentList.Tapped += (_, e) => Select((e.Source as StyledElement)?.DataContext as RecentFile);
        recentList.AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);

        message = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        messageCard = CreateMessageCard(message);
        recentHeader = new TextBlock { Text = "Recent", FontSize = ChromeStyle.FontSizeNormal };
        ChromeStyle.SetBrush(recentHeader, TextBlock.ForegroundProperty, ChromeStyle.MutedTextBrushKey);

        Content = new ScrollViewer
        {
            Content = new StackPanel
            {
                MaxWidth = PageWidth,
                Margin = new Thickness(ChromeStyle.SpacingExtraLarge),
                Spacing = ChromeStyle.SpacingLarge,
                VerticalAlignment = VerticalAlignment.Center,
                Children = { CreateHeader(), openButton, messageCard, recentHeader, recentList },
            },
        };
    }

    /// <summary>Occurs when the user wants to select a file in a dialog.</summary>
    public event EventHandler? OpenRequested;

    /// <summary>Occurs when the user selects a recent file.</summary>
    public event EventHandler<RecentFile>? FileSelected;

    /// <summary>Shows the recent files. Without a file, there is no list.</summary>
    /// <param name="files">The files, newest first.</param>
    public void ShowRecentFiles(IReadOnlyList<RecentFile> files)
    {
        // The caller changes its list later. The list box sees only a new list.
        recentList.ItemsSource = files.ToList();

        // The first file is the last open file. Enter opens it again.
        recentList.SelectedIndex = 0;
        recentHeader.IsVisible = files.Count > 0;
        recentList.IsVisible = files.Count > 0;
    }

    /// <summary>Gives the selected recent file the keyboard focus.</summary>
    public void FocusRecentFiles() => _ = recentList.ContainerFromIndex(0)?.Focus();

    /// <summary>Shows an error message, for example when the preview stops with an error.</summary>
    /// <param name="text">The message, or null to hide it.</param>
    public void ShowMessage(string? text)
    {
        message.Text = text;
        messageCard.IsVisible = text is not null;
    }

    private static StackPanel CreateHeader() =>
        new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = ChromeStyle.SpacingLarge,
            Children =
            {
                AppIcon.CreateFace(HeaderIconSize),
                new TextBlock
                {
                    Text = "AxView",
                    FontSize = ChromeStyle.FontSizeTitle,
                    FontWeight = FontWeight.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            },
        };

    private static Border CreateMessageCard(TextBlock message)
    {
        PathIcon icon = ChromeControls.CreateIcon(ChromeIcon.Error);
        icon.Margin = new Thickness(0, 0, ChromeStyle.SpacingMedium, 0);
        icon.VerticalAlignment = VerticalAlignment.Top;
        ChromeStyle.SetBrush(icon, PathIcon.ForegroundProperty, ChromeStyle.ErrorBrushKey);
        DockPanel.SetDock(icon, Dock.Left);
        Border card = new()
        {
            IsVisible = false,
            Padding = new Thickness(ChromeStyle.SpacingLarge),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(ChromeStyle.CornerRadius),
            Child = new DockPanel { Children = { icon, message } },
        };
        ChromeStyle.SetBrush(card, Border.BackgroundProperty, ChromeStyle.CardBrushKey);
        ChromeStyle.SetBrush(card, Border.BorderBrushProperty, ChromeStyle.ErrorBrushKey);
        return card;
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            Select(recentList.SelectedItem as RecentFile);
        }
    }

    private void Select(RecentFile? file)
    {
        if (file is not null)
        {
            FileSelected?.Invoke(this, file);
        }
    }
}
