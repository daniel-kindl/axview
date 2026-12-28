extern alias host;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;

using host::AxView.Host.UI;

namespace AxView.Tests.Host;

/// <summary>The scroll position of the preview stage when it shows the control gallery.</summary>
/// <remarks>The tests add the Fluent theme, because the selected items of a ListBox, a TreeView and a Menu need their templates.</remarks>
public sealed class GalleryScrollTests
{
    private const double ScrolledOffset = 300;

    [AvaloniaFact]
    public void Gallery_OnTheStage_OpensAtTheTop()
    {
        double offset = WithStage((_, viewer) => viewer.Offset.Y);

        Assert.Equal(0, offset);
    }

    [AvaloniaFact]
    public void Gallery_WiderThanTheStage_ScrollsToTheLastState()
    {
        double hidden = WithStage((preview, viewer) =>
        {
            viewer.Offset = new Vector(viewer.Extent.Width, 0);
            Dispatcher.UIThread.RunJobs();
            return preview.GetVisualDescendants().OfType<GalleryCell>().Max(cell => cell.TranslatePoint(new Point(cell.Bounds.Width, 0), viewer)!.Value.X)
                - viewer.Viewport.Width;
        });

        Assert.True(hidden <= 0, $"The last state is {hidden} outside the stage.");
    }

    [AvaloniaFact]
    public void Gallery_MadeAgain_KeepsTheScrollPosition()
    {
        double offset = WithStage((preview, viewer) =>
        {
            viewer.Offset = new Vector(0, ScrolledOffset);
            Dispatcher.UIThread.RunJobs();
            preview.Content = ControlGallery.Create(GallerySections.All);
            Dispatcher.UIThread.RunJobs();
            return viewer.Offset.Y;
        });

        Assert.Equal(ScrolledOffset, offset);
    }

    [AvaloniaFact]
    public void Gallery_FocusedControl_ScrollsIntoView()
    {
        double offset = WithStage((preview, viewer) =>
        {
            TextBox last = preview.GetLogicalDescendants().OfType<TextBox>().Last(box => box.IsEnabled && box.IsHitTestVisible);
            _ = last.Focus();
            Dispatcher.UIThread.RunJobs();
            return viewer.Offset.Y;
        });

        Assert.True(offset > 0, "The focused control did not scroll into view.");
    }

    // Shows the gallery on a stage in Fit, as the preview window does, and runs the action on the stage scroll viewer.
    private static double WithStage(Func<ContentControl, ScrollViewer, double> action)
    {
        Application app = Application.Current ?? throw new InvalidOperationException("The headless app is not running.");
        FluentTheme theme = [];
        app.Styles.Add(theme);
        try
        {
            ContentControl preview = new() { Content = ControlGallery.Create(GallerySections.All) };
            PreviewStage stage = new(preview);
            Window window = new() { Width = 800, Height = 600, Content = stage };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            ScrollViewer viewer = stage.GetVisualDescendants().OfType<ScrollViewer>().First();
            double result = action(preview, viewer);
            window.Close();
            return result;
        }
        finally
        {
            // The other tests run with no theme.
            _ = app.Styles.Remove(theme);
        }
    }
}
