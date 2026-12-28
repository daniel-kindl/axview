extern alias host;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

using host::AxView.Host.UI;
using host::AxView.Protocol;

namespace AxView.Tests.Host;

public sealed class PreviewStageTests
{
    private const double StageWidth = 800;
    private const double StageHeight = 600;

    [AvaloniaFact]
    public void Fit_FillsTheStageWithNoCard()
    {
        ContentControl preview = new();
        PreviewStage stage = new(preview) { Size = new PreviewSize(PreviewSizePreset.Custom, 400, 300) };

        stage.Size = PreviewSize.Fit;
        Window window = Show(stage);

        Assert.Equal(new Size(StageWidth, StageHeight), preview.Bounds.Size);
        Assert.False(preview.IsSet(Layoutable.WidthProperty));
        Assert.False(preview.IsSet(Layoutable.HeightProperty));
        Assert.Equal(default, CardOf(preview).BorderThickness);
        Assert.False(SizeLabelOf(stage).IsVisible);
        Assert.False(BackdropOf(stage).IsVisible);
        window.Close();
    }

    // A window of the app gives its content the width of the window. The preview must do the same.
    [AvaloniaTheory]
    [InlineData(1)]
    [InlineData(2)]
    public void Fit_LongText_WrapsAtTheWidthOfTheStage(double zoom)
    {
        TextBlock text = new() { TextWrapping = TextWrapping.Wrap, Text = string.Join(' ', Enumerable.Repeat("departure", 100)) };
        ContentControl preview = new() { Content = text };
        PreviewStage stage = new(preview) { Zoom = zoom };

        Window window = Show(stage);

        Assert.InRange(text.Bounds.Width, 1, StageWidth / zoom);
        Assert.Equal(StageWidth / zoom, preview.Bounds.Width);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Fit_ViewWithALargerWidthOfItsOwn_ScrollsToItsRightEdge(bool isMinimum)
    {
        const double WideWidth = StageWidth + 300;
        const double Inset = 20;
        Border wide = isMinimum ? new Border { MinWidth = WideWidth } : new Border { Width = WideWidth };
        wide.Margin = new Thickness(Inset);
        ContentControl preview = new() { Content = new Border { Padding = new Thickness(Inset), BorderThickness = new Thickness(Inset), Child = wide } };
        PreviewStage stage = new(preview);

        Window window = Show(stage);
        ScrollViewer scroller = ScrollerOf(stage);
        double extent = scroller.Extent.Width;
        scroller.Offset = new Vector(extent, 0);
        Dispatcher.UIThread.RunJobs();
        double right = wide.TranslatePoint(new Point(wide.Bounds.Width, 0), stage)?.X ?? throw new InvalidOperationException("The view is not in the stage.");
        preview.Content = new Border { MinWidth = 100 };
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(WideWidth + (6 * Inset), extent);
        Assert.Equal(StageWidth - (3 * Inset), right);
        Assert.Equal(StageWidth, scroller.Extent.Width);
        Assert.Equal(StageWidth, preview.Bounds.Width);
        window.Close();
    }

    [AvaloniaFact]
    public void Preset_ShowsTheCardCentered_AndTheSizeBelowIt()
    {
        ContentControl preview = new();
        PreviewStage stage = new(preview) { Size = new PreviewSize(PreviewSizePreset.Custom, 400, 300) };

        Window window = Show(stage);
        Border card = CardOf(preview);
        TextBlock sizeLabel = SizeLabelOf(stage);
        Point cardTopLeft = card.TranslatePoint(default, stage) ?? throw new InvalidOperationException("The card is not in the stage.");
        Point labelTopLeft = sizeLabel.TranslatePoint(default, stage) ?? throw new InvalidOperationException("The label is not in the stage.");
        window.Close();

        Assert.Equal(new Size(400, 300), preview.Bounds.Size);
        Assert.NotEqual(default, card.BorderThickness);
        Assert.NotEqual(0, card.BoxShadow.Count);
        Assert.Equal(StageWidth / 2, cardTopLeft.X + (card.Bounds.Width / 2), precision: 0);
        Assert.True(sizeLabel.IsVisible);
        Assert.True(BackdropOf(stage).IsVisible);
        Assert.Equal("400 × 300", sizeLabel.Text);
        Assert.True(labelTopLeft.Y >= cardTopLeft.Y + card.Bounds.Height, "The size is not below the card.");
    }

    [AvaloniaFact]
    public void Preset_LargerThanTheStage_KeepsItsSize()
    {
        ContentControl preview = new();
        PreviewStage stage = new(preview) { Size = new PreviewSize(PreviewSizePreset.Desktop, 1920, 1080) };

        Window window = Show(stage);
        window.Close();

        Assert.Equal(new Size(1920, 1080), preview.Bounds.Size);
    }

    private static Window Show(PreviewStage stage)
    {
        // A scroll viewer with no theme does not scroll. The styles come before the content, because the content takes its theme one time.
        Window window = new() { Width = StageWidth, Height = StageHeight, Styles = { new FluentTheme() }, Content = stage };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    // A preview with no background of its own shows the window background in Fit, not the backdrop.
    private static Border BackdropOf(PreviewStage stage) => stage.Children.OfType<Border>().Single();

    private static Border CardOf(Control preview) => Assert.IsType<Border>(preview.Parent);

    private static ScrollViewer ScrollerOf(PreviewStage stage) => stage.Children.OfType<ScrollViewer>().Single();

    private static TextBlock SizeLabelOf(PreviewStage stage) => stage.GetLogicalDescendants().OfType<TextBlock>().Single();
}
