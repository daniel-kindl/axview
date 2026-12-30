using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

using AxView.Chrome;

namespace AxView.Building;

/// <summary>Shows the build of the app while no host runs: the app name, the time, and the last lines of the build output.</summary>
/// <remarks>The page stays after the build, until the window of the host shows.</remarks>
internal sealed class BuildPage : UserControl, IBuildProgress
{
    private const double PageWidth = 440;
    private const double BarHeight = 3;
    private const int LineCount = 3;

    private static readonly TimeSpan timerInterval = TimeSpan.FromSeconds(1);

    [SuppressMessage(
        "Usage",
        "CA2213",
        Justification = "The build reads the token after Dispose. A source without a timer holds no resources.")]
    private readonly CancellationTokenSource cancellation = new();
    private readonly Stopwatch stopwatch = Stopwatch.StartNew();
    private readonly Dispatcher dispatcher = Dispatcher.UIThread;
    private readonly DispatcherTimer timer;
    private readonly TextBlock elapsed;
    private readonly TextBlock[] lines = new TextBlock[LineCount];
    private readonly Button cancelButton;
    private bool isDisposed;

    /// <summary>Creates the page and starts the time.</summary>
    /// <param name="appName">The assembly name of the app that the build makes.</param>
    public BuildPage(string appName)
    {
        TextBlock heading = new()
        {
            Text = $"Building {appName}",
            FontSize = ChromeStyle.FontSizeHeading,
            FontWeight = FontWeight.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        elapsed = new TextBlock();
        ChromeStyle.SetBrush(elapsed, TextBlock.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
        ProgressBar bar = new() { IsIndeterminate = true, Height = BarHeight, MinHeight = BarHeight };
        ChromeStyle.SetBrush(bar, TemplatedControl.ForegroundProperty, ChromeStyle.AccentBrushKey);
        ChromeStyle.SetBrush(bar, TemplatedControl.BackgroundProperty, ChromeStyle.BorderBrushKey);
        cancelButton = new Button { Content = "Cancel" };
        cancelButton.Click += (_, _) => Cancel();

        // The height does not change with the number of lines. Else the page would move.
        StackPanel output = new() { Spacing = ChromeStyle.SpacingSmall };
        for (int i = 0; i < LineCount; i++)
        {
            lines[i] = new TextBlock
            {
                Text = string.Empty,
                FontFamily = ChromeStyle.Monospace,
                FontSize = ChromeStyle.FontSizeNormal,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            ChromeStyle.SetBrush(lines[i], TextBlock.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
            output.Children.Add(lines[i]);
        }

        Content = new StackPanel
        {
            MaxWidth = PageWidth,
            Margin = new Thickness(ChromeStyle.SpacingExtraLarge),
            Spacing = ChromeStyle.SpacingLarge,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { new StackPanel { Spacing = ChromeStyle.SpacingSmall, Children = { heading, elapsed } }, bar, output, cancelButton },
        };

        timer = new DispatcherTimer(timerInterval, DispatcherPriority.Normal, (_, _) => ShowElapsed());
        timer.Start();
        ShowElapsed();
    }

    /// <summary>Occurs when the build stops.</summary>
    public event EventHandler? Stopped;

    /// <inheritdoc />
    public CancellationToken Cancellation => cancellation.Token;

    /// <inheritdoc />
    /// <remarks>The build calls this method on a worker thread. Thus it must not ask for the dispatcher of the current thread.</remarks>
    public void Report(string value) => dispatcher.Post(() => ShowLine(value.Trim()));

    /// <summary>Cancels the build. Does nothing after the build.</summary>
    public void Cancel()
    {
        if (!isDisposed)
        {
            cancelButton.IsEnabled = false;
            cancellation.Cancel();
        }
    }

    /// <summary>Stops the time. The build is not canceled.</summary>
    public void Dispose()
    {
        isDisposed = true;
        timer.Stop();
        cancelButton.IsEnabled = false;
        Stopped?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Gives the time of the build, for example <c>12 s</c> or <c>1 min 15 s</c>.</summary>
    /// <param name="elapsed">The time since the build started.</param>
    /// <returns>The text.</returns>
    public static string FormatElapsed(TimeSpan elapsed) =>
        elapsed < TimeSpan.FromMinutes(1)
            ? string.Create(CultureInfo.InvariantCulture, $"X{elapsed.Seconds} s")
            : string.Create(CultureInfo.InvariantCulture, $"{(int)elapsed.TotalMinutes} min {elapsed.Seconds} s");

    private void ShowLine(string line)
    {
        TextBlock? free = lines.FirstOrDefault(text => text.Text!.Length == 0);
        if (free is null)
        {
            for (int i = 1; i < LineCount; i++)
            {
                lines[i - 1].Text = lines[i].Text;
            }

            free = lines[^1];
        }

        free.Text = line;
    }

    private void ShowElapsed() => elapsed.Text = FormatElapsed(stopwatch.Elapsed);
}
