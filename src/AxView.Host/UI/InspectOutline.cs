using Avalonia;
using Avalonia.Controls;

using AxView.Chrome;

namespace AxView.Host.UI;

/// <summary>Draws a frame around the selected element of the preview, and a lighter one around the element below the pointer.</summary>
/// <remarks>It lies over the preview and does not take the pointer.</remarks>
internal sealed class InspectOutline : Canvas
{
    private const double FrameThickness = 2;
    private const double HoverFrameThickness = 1;
    private const double HoverFillOpacity = 0.15;

    private readonly Border frame = CreateFrame(FrameThickness);
    private readonly Border hoverFrame = CreateFrame(HoverFrameThickness);

    /// <summary>Creates the layer without a frame.</summary>
    public InspectOutline()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
        Border fill = new() { Opacity = HoverFillOpacity };
        ChromeStyle.SetBrush(fill, Border.BackgroundProperty, ChromeStyle.AccentBrushKey);
        hoverFrame.Child = fill;
        Children.Add(hoverFrame);
        Children.Add(frame);
    }

    /// <summary>Gets the place of the frame of the selected element, or null when the layer shows none.</summary>
    public Rect? Frame { get; private set; }

    /// <summary>Gets the place of the frame of the element below the pointer, or null when the layer shows none.</summary>
    public Rect? HoverFrame { get; private set; }

    /// <summary>Puts the frame around the selected element.</summary>
    /// <param name="element">The element, or null for no frame.</param>
    public void Show(Visual? element) => Frame = Place(frame, Frame, element);

    /// <summary>Puts the lighter frame around the element below the pointer.</summary>
    /// <param name="element">The element, or null for no frame.</param>
    public void ShowHover(Visual? element) => HoverFrame = Place(hoverFrame, HoverFrame, element);

    private static Border CreateFrame(double thickness)
    {
        Border border = new() { BorderThickness = new Thickness(thickness), IsVisible = false };
        ChromeStyle.SetBrush(border, Border.BorderBrushProperty, ChromeStyle.AccentBrushKey);
        return border;
    }

    private Rect? Place(Border border, Rect? old, Visual? element)
    {
        Rect? bounds = element?.TransformToVisual(this) is Matrix matrix ? new Rect(element.Bounds.Size).TransformToAABB(matrix) : null;

        // The inspector calls this after each layout. A new value for the same place would start a layout again.
        if (bounds == old)
        {
            return old;
        }

        border.IsVisible = bounds is not null;
        if (bounds is Rect rect)
        {
            SetLeft(border, rect.X);
            SetTop(border, rect.Y);
            border.Width = rect.Width;
            border.Height = rect.Height;
        }

        return bounds;
    }
}
