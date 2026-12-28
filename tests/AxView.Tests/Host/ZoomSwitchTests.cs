extern alias host;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;

using host::AxView.Host.UI;
using host::AxView.Protocol;

namespace AxView.Tests.Host;

public sealed class ZoomSwitchTests
{
    private const double StageWidth = 800;
    private const double StageHeight = 600;

    [AvaloniaTheory]
    [InlineData(100, 100)]
    [InlineData(150, 150)]
    [InlineData(110, 100)]
    [InlineData(int.MinValue, 25)]
    [InlineData(int.MaxValue, 400)]
    public void Percent_SelectsTheNearestLevel(int percent, int expected)
    {
        PreviewStage stage = new(new Border());

        ZoomSwitch zoom = new(stage) { Percent = percent };

        Assert.Equal(expected, zoom.Percent);
        Assert.Equal(expected / 100.0, stage.Zoom);
    }

    [AvaloniaFact]
    public void Step_StopsAtTheFirstAndTheLastLevel()
    {
        ZoomSwitch zoom = new(new PreviewStage(new Border()));

        zoom.Step(1);
        int next = zoom.Percent;
        zoom.Step(100);
        int last = zoom.Percent;
        zoom.Step(-100);

        Assert.Equal(125, next);
        Assert.Equal(400, last);
        Assert.Equal(25, zoom.Percent);
    }

    [AvaloniaFact]
    public void Zoom_OfASizePreset_KeepsTheLayoutSizeAndScalesThePicture()
    {
        Border preview = new();
        PreviewStage stage = new(preview) { Size = new PreviewSize(PreviewSizePreset.Custom, 200, 100) };
        _ = new ZoomSwitch(stage) { Percent = 200 };

        Window window = Show(stage);
        Rect shown = ShownBounds(preview, stage);
        window.Close();

        Assert.Equal(new Size(200, 100), preview.Bounds.Size);
        Assert.Equal(new Size(400, 200), shown.Size);
        Assert.Equal(StageWidth / 2, shown.Center.X, precision: 0);
    }

    [AvaloniaFact]
    public void Zoom_BackToTheRealSize_ShowsThePictureInTheLayoutSize()
    {
        Border preview = new();
        PreviewStage stage = new(preview) { Size = new PreviewSize(PreviewSizePreset.Custom, 200, 100) };
        ZoomSwitch zoom = new(stage) { Percent = 200 };
        Window window = Show(stage);

        zoom.Percent = 100;
        Dispatcher.UIThread.RunJobs();
        Rect shown = ShownBounds(preview, stage);
        window.Close();

        Assert.Equal(new Size(200, 100), shown.Size);
    }

    [AvaloniaTheory]
    [InlineData(200)]
    [InlineData(50)]
    public void Zoom_InFit_StillFillsTheStage(int percent)
    {
        Border preview = new();
        PreviewStage stage = new(preview);
        _ = new ZoomSwitch(stage) { Percent = percent };

        Window window = Show(stage);
        Rect shown = ShownBounds(preview, stage);
        window.Close();

        Assert.Equal(new Rect(0, 0, StageWidth, StageHeight), shown);
        Assert.Equal(StageWidth * 100 / percent, preview.Bounds.Width);
    }

    [AvaloniaFact]
    public void Wheel_WithTheCommandKey_ChangesTheZoom_AndTheViewDoesNotGetIt()
    {
        int viewWheels = 0;
        Border preview = new() { Background = Brushes.White };
        preview.PointerWheelChanged += (_, _) => viewWheels++;
        PreviewStage stage = new(preview);
        ZoomSwitch zoom = new(stage);
        Window window = Show(stage);
        Point center = new(StageWidth / 2, StageHeight / 2);

        window.MouseWheel(center, new Vector(0, 1), RawInputModifiers.Control);
        int zoomedIn = zoom.Percent;
        window.MouseWheel(center, new Vector(0, -0.5), RawInputModifiers.Control);
        int afterHalfAStep = zoom.Percent;
        window.MouseWheel(center, new Vector(0, -0.5), RawInputModifiers.Control);
        int zoomedOut = zoom.Percent;
        int viewWheelsWithTheKey = viewWheels;
        window.MouseWheel(center, new Vector(0, 1));
        window.Close();

        Assert.Equal(125, zoomedIn);
        Assert.Equal(125, afterHalfAStep);
        Assert.Equal(100, zoomedOut);
        Assert.Equal(0, viewWheelsWithTheKey);
        Assert.Equal(1, viewWheels);
        Assert.Equal(100, zoom.Percent);
    }

    private static Window Show(PreviewStage stage)
    {
        Window window = new() { Width = StageWidth, Height = StageHeight, Content = stage };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static Rect ShownBounds(Control preview, Visual stage) =>
        new Rect(preview.Bounds.Size).TransformToAABB(Assert.NotNull(preview.TransformToVisual(stage)));
}
