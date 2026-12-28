using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.Threading;

using AxView.Building;
using AxView.Chrome;
using AxView.Tests.Fixtures;

namespace AxView.Tests.Launcher;

public sealed class BuildPageTests
{
    [AvaloniaFact]
    public void BuildPage_ShowsTheAppName()
    {
        using BuildPage page = new("Desktop");

        Assert.Contains(Texts(page), text => text.Contains("Desktop", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    public void Report_ShowsTheLastLinesOfTheBuild()
    {
        using BuildPage page = new("Desktop");

        foreach (string line in new[] { "Restore", "  Core -> Core.dll", "  Ui -> Ui.dll", "  Desktop -> Desktop.dll" })
        {
            page.Report(line);
        }

        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["Core -> Core.dll", "Ui -> Ui.dll", "Desktop -> Desktop.dll"], Texts(page).Where(text => text.EndsWith(".dll", StringComparison.Ordinal)));
        Assert.DoesNotContain("Restore", Texts(page));
    }

    [AvaloniaFact]
    public void CancelButton_CancelsTheBuild()
    {
        using BuildPage page = new("Desktop");

        CancelOf(page).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Assert.True(page.Cancellation.IsCancellationRequested);
    }

    [AvaloniaFact]
    public void Dispose_DoesNotCancelTheBuild_AndTurnsTheButtonOff()
    {
        using BuildPage page = new("Desktop");

        page.Dispose();
        page.Cancel();

        Assert.False(page.Cancellation.IsCancellationRequested);
        Assert.False(CancelOf(page).IsEnabled);
    }

    [Theory]
    [InlineData(0, "0 s")]
    [InlineData(75, "1 min 15 s")]
    [InlineData(3725, "62 min 5 s")]
    public void FormatElapsed_GivesMinutesAndSeconds(int seconds, string expected) =>
        Assert.Equal(expected, BuildPage.FormatElapsed(TimeSpan.FromSeconds(seconds)));

    [AvaloniaFact]
    public void BuildPage_ShowsTheLinesInMonospace()
    {
        using BuildPage page = new("Desktop");

        page.Report("  Desktop -> Desktop.dll");
        Dispatcher.UIThread.RunJobs();

        TextBlock line = page.GetLogicalDescendants().OfType<TextBlock>().Single(text => text.Text == "Desktop -> Desktop.dll");
        Assert.Equal(ChromeStyle.Monospace, line.FontFamily);
    }

    [AvaloniaFact]
    public void BuildPage_TakesEachBrushFromTheChromeStyle()
    {
        using BuildPage page = new("Desktop");
        Window window = new() { Content = page, RequestedThemeVariant = ThemeVariant.Dark };
        window.Resources.MergedDictionaries.Add(ChromeStyle.CreateResources());

        ChromeBrushes.AssertFromChromeStyle(window, ThemeVariant.Dark);
    }

    private static Button CancelOf(BuildPage page) =>
        page.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, "Cancel"));

    private static string[] Texts(BuildPage page) =>
        [.. page.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? string.Empty)];
}
