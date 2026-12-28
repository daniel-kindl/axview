extern alias host;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;

using host::AxView.Chrome;
using host::AxView.Host.UI;

namespace AxView.Tests.Host;

public sealed class FileRowTests
{
    [Theory]
    [InlineData("View", "View")]
    [InlineData("Styles", "Styles")]
    [InlineData("Resources", "Resources")]
    [InlineData("Gallery", "Gallery")]
    public void IconOf_GivesTheIconOfTheKind(string kind, string icon) =>
        Assert.Equal(Enum.Parse<ChromeIcon>(icon), FileRow.IconOf(Enum.Parse<FileKind>(kind)));

    [AvaloniaFact]
    public void New_ShowsTheIconAndTheTitle_AndThePathAsATip()
    {
        FileRow row = new(new FileListEntry("Main", "Views", "Views/Main.axaml", FileKind.View));

        _ = Assert.Single(row.GetLogicalDescendants().OfType<PathIcon>());
        Assert.Equal(["Main"], row.GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text));
        Assert.Equal("Views/Main.axaml", ToolTip.GetTip(row));
    }

    [AvaloniaFact]
    public void New_AFileThatDoesNotLoad_ShowsAMark()
    {
        FileRow row = new(new FileListEntry("Main", "Views", "Views/Main.axaml", FileKind.View)) { HasError = true };

        Assert.Equal(["Error", "Main"], row.GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text));
    }

    // WCAG 2.2 asks for a contrast of 3:1 for a part that shows a state.
    [AvaloniaTheory]
    [InlineData("Light", null)]
    [InlineData("Light", ":pointerover")]
    [InlineData("Light", ":pressed")]
    [InlineData("Dark", null)]
    [InlineData("Dark", ":pointerover")]
    [InlineData("Dark", ":pressed")]
    public void SelectionBar_HasContrastToTheSelectedRow(string variant, string? state)
    {
        // The theme must exist before the window, so the controls get their templates. The other tests run with no theme.
        Application app = Assert.IsType<Application>(Application.Current, exactMatch: false);
        FluentTheme theme = [];
        app.Styles.Add(theme);
        double contrast;
        Color background;
        try
        {
            ListBox list = new()
            {
                ItemsSource = new[] { new FileListEntry("Main", "Views", "Views/Main.axaml", FileKind.View) },
                ItemTemplate = new FuncDataTemplate<FileListEntry>((entry, _) => entry is null ? new Panel() : new FileRow(entry)),
                Styles = { FileRow.CreateSelectionStyles() },
                SelectedIndex = 0,
            };
            Window window = new()
            {
                Content = list,
                RequestedThemeVariant = variant == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light,
            };
            window.Resources.MergedDictionaries.Add(ChromeStyle.CreateResources());
            ChromeControlStyles.Apply(list);
            window.Show();
            Dispatcher.UIThread.RunJobs();
            ListBoxItem item = window.GetVisualDescendants().OfType<ListBoxItem>().Single();
            if (state is not null)
            {
                ((IPseudoClasses)item.Classes).Set(":pointerover", true);
                ((IPseudoClasses)item.Classes).Set(state, true);
            }

            Border bar = item.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("axview-selection-bar"));
            IBrush? rowBrush = item.GetVisualDescendants().OfType<ContentPresenter>().First().Background;
            background = Blend(rowBrush, Blend(list.Background, ColorOf(window.Background)));
            contrast = Contrast(ColorOf(bar.Background), background);
            window.Close();
        }
        finally
        {
            _ = app.Styles.Remove(theme);
        }

        Assert.True(contrast >= 3, $"The contrast is {contrast:F2}. The row is {background}.");
    }

    private static Color ColorOf(IBrush? brush) => Assert.IsType<ISolidColorBrush>(brush, exactMatch: false).Color;

    private static Color Blend(IBrush? brush, Color below)
    {
        if (brush is not ISolidColorBrush solid)
        {
            return below;
        }

        double opacity = solid.Opacity * solid.Color.A / 255;
        byte Mix(byte top, byte bottom) => (byte)Math.Round((top * opacity) + (bottom * (1 - opacity)));
        return Color.FromRgb(Mix(solid.Color.R, below.R), Mix(solid.Color.G, below.G), Mix(solid.Color.B, below.B));
    }

    private static double Contrast(Color first, Color second)
    {
        double a = Luminance(first);
        double b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(Color color)
    {
        static double Linear(byte channel)
        {
            double value = channel / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Linear(color.R)) + (0.7152 * Linear(color.G)) + (0.0722 * Linear(color.B));
    }
}
