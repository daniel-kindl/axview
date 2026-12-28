using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

using AxView.Building;
using AxView.Chrome;
using AxView.Picker;
using AxView.Protocol;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class LauncherWindowTests
{
    private static readonly DateTime today = new(2026, 12, 28);

    [AvaloniaFact]
    public void RecentFileItem_ShowsTheFileName_TheDay_AndTheFolder()
    {
        string path = Path.Combine(Path.GetPathRoot(Path.GetTempPath())!, "Project", "Views", "MainView.axaml");

        RecentFileItem item = new(new RecentFile(path, new DateOnly(2026, 12, 28)), today);

        string?[] texts = [.. item.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text)];
        string?[] expected = ["Today", "MainView", Path.GetDirectoryName(path)];
        Assert.Equal(expected, texts);
        Assert.Equal(path, ToolTip.GetTip(item));
        _ = Assert.Single(item.GetLogicalDescendants().OfType<PathIcon>());
    }

    [AvaloniaFact]
    public void RecentFileItem_WithoutADay_ShowsNone()
    {
        RecentFileItem item = new(new RecentFile("/Project/MainView.axaml", null), today);

        Assert.Equal(2, item.GetLogicalDescendants().OfType<TextBlock>().Count());
    }

    [Theory]
    [InlineData("2026-12-28", "Today")]
    [InlineData("2026-12-27", "Yesterday")]
    [InlineData("2026-12-01", "1 Dec")]
    [InlineData("2025-12-28", "28 Dec 2025")]
    public void FormatDay_GivesAShortText(string day, string expected) =>
        Assert.Equal(expected, RecentFileItem.FormatDay(DateOnly.Parse(day, System.Globalization.CultureInfo.InvariantCulture), DateOnly.FromDateTime(today)));

    [AvaloniaFact]
    public void Start_WithNoRecentFile_ShowsNoList()
    {
        using TempDir dir = new();

        LauncherWindow window = Create(dir);

        Assert.False(VisibleText(window, "Recent"));
        Assert.False(ListOf(window).IsVisible);
    }

    [AvaloniaFact]
    public void Start_SelectsTheLastOpenFile()
    {
        using TempDir dir = new();
        string last = dir.Write("Views/Last.axaml");

        LauncherWindow window = Create(dir, dir.Write("Views/Old.axaml"), last);

        Assert.True(VisibleText(window, "Recent"));
        Assert.Equal(last, Assert.IsType<RecentFile>(ListOf(window).SelectedItem).Path);
    }

    [AvaloniaFact]
    public void Start_ShowsTheIcon_TheName_AndThePrimaryButton()
    {
        using TempDir dir = new();

        LauncherWindow window = Create(dir);

        Assert.True(VisibleText(window, "AxView"));
        StartPage page = window.GetLogicalDescendants().OfType<StartPage>().Single();
        _ = Assert.Single(page.GetLogicalDescendants().OfType<Control>(), control => control.Classes.Contains(AppIcon.FaceClass));
        Button open = window.GetLogicalDescendants().OfType<Button>().Single(button => button.Content is "Open a file…");
        Assert.Contains("accent", open.Classes);
    }

    [AvaloniaFact]
    public void ShowMessage_ShowsTheMessageAsAnErrorCard()
    {
        using TempDir dir = new();
        LauncherWindow window = Create(dir);
        window.RequestedThemeVariant = ThemeVariant.Light;

        window.ShowMessage("The build failed.");

        TextBlock message = window.GetLogicalDescendants().OfType<TextBlock>().Single(text => text.Text == "The build failed.");
        Border card = message.GetLogicalAncestors().OfType<Border>().First();
        Assert.True(card.IsVisible);
        Color border = Assert.IsType<ISolidColorBrush>(card.BorderBrush, exactMatch: false).Color;
        Assert.Equal(ChromeBrushes.ColorOf(ChromeStyle.ErrorBrushKey, ThemeVariant.Light), border);
        Assert.False(message.IsSet(TextBlock.ForegroundProperty));
        _ = Assert.Single(card.GetLogicalDescendants().OfType<PathIcon>());
    }

    [AvaloniaFact]
    public void Window_HasThePlaceAndTheColorsOfThePreviewWindow()
    {
        using TempDir dir = new();
        _ = dir.Write("settings.json", """{ "Window": { "Mode": "Normal", "X": 30, "Y": 40, "Width": 900, "Height": 600 }, "WindowTheme": "Dark" }""");

        LauncherWindow window = Create(dir);

        Assert.Equal(new PixelPoint(30, 40), window.Position);
        Assert.Equal(new Size(900, 600), new Size(window.Width, window.Height));
        Assert.Equal(ThemeVariant.Dark, window.RequestedThemeVariant);
    }

    [AvaloniaFact]
    public void ShowBuild_KeepsTheWindow_UntilThePreviewShows()
    {
        using TempDir dir = new();
        LauncherWindow window = Create(dir);
        LauncherDisplay display = new(() => window);

        IBuildProgress build = display.Show("Desktop");
        bool isShown = window.IsVisible && VisibleText(window, "Building Desktop");
        build.Dispose();
        bool isShownAfterTheBuild = window.IsVisible;
        display.CloseWindow();

        Assert.True(isShown);
        Assert.True(isShownAfterTheBuild);
        Assert.False(window.IsVisible);
        Assert.False(build.Cancellation.IsCancellationRequested);
    }

    [AvaloniaFact]
    public void EndOfTheBuild_SavesThePlace_ForThePreviewWindow()
    {
        using TempDir dir = new();
        LauncherWindow window = Create(dir);
        BuildPage build = window.ShowBuild("Desktop");
        window.Position = new PixelPoint(70, 80);

        build.Dispose();

        WindowPlacement? saved = Settings.Load(SettingsFile(dir)).Window;
        Assert.Equal(new PixelPoint(70, 80), new PixelPoint(saved!.X, saved.Y));
        window.Hide();
    }

    [AvaloniaFact]
    public void Close_ByTheUserDuringTheBuild_CancelsTheBuild()
    {
        using TempDir dir = new();
        LauncherWindow window = Create(dir);
        LauncherDisplay display = new(window);
        IBuildProgress build = display.Show("Desktop");

        window.Close();

        Assert.True(build.Cancellation.IsCancellationRequested);
        Assert.True(display.Closed.IsCancellationRequested);
        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public void Close_ByTheUserAfterTheBuild_EndsTheSession()
    {
        using TempDir dir = new();
        LauncherWindow window = Create(dir);
        LauncherDisplay display = new(window);
        display.Show("Desktop").Dispose();

        window.Close();

        Assert.True(display.Closed.IsCancellationRequested);
    }

    [AvaloniaFact]
    public void ShowBuild_AfterTheUserClosedTheWindow_StaysHiddenAndCancelsTheBuild()
    {
        using TempDir dir = new();
        LauncherWindow window = Create(dir);
        _ = window.ShowBuild("Shell");
        window.Close();

        BuildPage build = window.ShowBuild("Desktop");

        Assert.True(build.Cancellation.IsCancellationRequested);
        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public void CancelButton_DoesNotEndTheSession()
    {
        using TempDir dir = new();
        LauncherWindow window = Create(dir);
        LauncherDisplay display = new(window);
        IBuildProgress build = display.Show("Desktop");

        Button cancel = window.GetLogicalDescendants().OfType<Button>().Single(button => button.Content is "Cancel");
        cancel.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        bool isShown = window.IsVisible;
        window.Hide();

        Assert.True(build.Cancellation.IsCancellationRequested);
        Assert.False(display.Closed.IsCancellationRequested);
        Assert.True(isShown);
    }

    [AvaloniaFact]
    public void CloseWindow_WithoutABuild_HidesTheStartPage()
    {
        using TempDir dir = new();
        LauncherWindow window = Create(dir);
        window.Show();

        new LauncherDisplay(window).CloseWindow();

        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public void ShowRecentFiles_AfterANewFile_ShowsIt()
    {
        using TempDir dir = new();
        RecentFiles recent = new(SettingsFile(dir));
        StartPage page = new();
        page.ShowRecentFiles(recent.Files);
        ListBox list = page.GetLogicalDescendants().OfType<ListBox>().Single();
        int countBefore = list.ItemCount;

        recent.Add(dir.Write("Views/New.axaml"));
        page.ShowRecentFiles(recent.Files);

        Assert.Equal(0, countBefore);
        Assert.Equal(1, list.ItemCount);
        Assert.NotNull(list.SelectedItem);
    }

    [AvaloniaFact]
    public void Enter_AfterTheStart_OpensTheLastFile_AndShowsItsError()
    {
        // The rows need a theme to exist.
        Application app = Application.Current ?? throw new InvalidOperationException("The headless app is not running.");
        FluentTheme theme = [];
        app.Styles.Add(theme);
        try
        {
            using TempDir dir = new();
            string missing = Path.Combine(dir.Path, "Missing.axaml");
            LauncherWindow window = Create(dir, missing);
            window.Show();
            Dispatcher.UIThread.RunJobs();
            string? rowName = AutomationProperties.GetName(ListOf(window).ContainerFromIndex(0)!);

            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Dispatcher.UIThread.RunJobs();
            bool isShown = window.IsVisible;
            bool hasError = window.GetLogicalDescendants().OfType<TextBlock>()
                .Any(text => text.IsEffectivelyVisible && text.TextWrapping == TextWrapping.Wrap && text.Text?.Contains(missing, StringComparison.Ordinal) == true);
            window.Close();

            Assert.Equal(missing, rowName);
            Assert.True(isShown);
            Assert.True(hasError);
            Assert.False(window.IsVisible);
        }
        finally
        {
            _ = app.Styles.Remove(theme);
        }
    }

    private static string SettingsFile(TempDir dir) => Path.Combine(dir.Path, "settings.json");

    private static LauncherWindow Create(TempDir dir, params string[] files)
    {
        RecentFiles recent = new(SettingsFile(dir));
        foreach (string file in files)
        {
            recent.Add(file);
        }

        return new LauncherWindow(recent);
    }

    private static ListBox ListOf(Window window) => window.GetLogicalDescendants().OfType<ListBox>().Single();

    private static bool VisibleText(Window window, string text) =>
        window.GetLogicalDescendants().OfType<TextBlock>().Any(t => t.Text == text && t.IsVisible);
}
