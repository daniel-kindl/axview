using Avalonia;
using Avalonia.Controls;

using AxView.Chrome;

namespace AxView.Host.UI;

/// <summary>Draws a frame around an element of the preview. It lies over the preview and does not take the pointer.</summary>
internal sealed class InspectOutline : Canvas
{
    private const double FrameThickness = 2;

    private readonly Border frame = new() { BorderThickness = new Thickness(FrameThickness), IsVisible = false };

    /// <summary>Creates the layer without a frame.</summary>
    public InspectOutline()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
        ChromeStyle.SetBrush(frame, Border.BorderBrushProperty, ChromeStyle.AccentBrushKey);
        Children.Add(frame);
    }

    /// <summary>Gets the place of the frame, or null when the layer shows none.</summary>
    public Rect? Frame { get; private set; }

    /// <summary>Puts the frame around an element.</summary>
    /// <param name="element">The element, or null for no frame.</param>
    public void Show(Visual? element)
    {
        Rect? bounds = element?.TransformToVisual(this) is Matrix matrix ? new Rect(element.Bounds.Size).TransformToAABB(matrix) : null;
        if (bounds == Frame)
        {
            return;
        }

        Frame = bounds;
        frame.IsVisible = bounds is not null;
        if (bounds is Rect rect)
        {
            SetLeft(frame, rect.X);
            SetTop(frame, rect.Y);
            frame.Width = rect.Width;
            frame.Height = rect.Height;
        }
    }
}
