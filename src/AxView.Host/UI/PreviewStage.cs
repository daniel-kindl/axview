using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

using AxView.Chrome;
using AxView.Protocol;

namespace AxView.Host.UI;

/// <summary>Shows the preview in the size that the user selects.</summary>
/// <remarks>
/// Fit fills the stage with the preview.
/// A size shows the preview as a centered card on a neutral backdrop, with the size below it.
/// A card that is larger than the stage scrolls.
/// The zoom scales the preview after its layout. The size label shows the size without the zoom.
/// </remarks>
internal sealed class PreviewStage : Panel
{
    private readonly Control preview;
    private readonly Border backdrop = new();
    private readonly Border card;
    private readonly LayoutTransformControl zoomed;
    private readonly TextBlock sizeLabel;
    private readonly DockPanel layout;

    /// <summary>Puts the preview on the stage. Fit is the first size.</summary>
    /// <param name="preview">The preview. The stage sets its width and height.</param>
    public PreviewStage(Control preview)
    {
        this.preview = preview;
        card = new Border { Child = preview };
        ChromeStyle.SetBrush(card, Border.BorderBrushProperty, ChromeStyle.BorderBrushKey);

        // The control clips its content by default. The clip would cut the shadow of the card.
        zoomed = new LayoutTransformControl { Child = card, ClipToBounds = false };
        sizeLabel = new TextBlock
        {
            FontSize = ChromeStyle.FontSizeSmall,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, ChromeStyle.SpacingMedium, 0, 0),
        };
        ChromeStyle.SetBrush(sizeLabel, TextBlock.ForegroundProperty, ChromeStyle.MutedTextBrushKey);
        DockPanel.SetDock(sizeLabel, Dock.Bottom);
        layout = new DockPanel { Children = { sizeLabel, zoomed } };

        // A preview with no background of its own shows the window background in Fit.
        ChromeStyle.SetBrush(backdrop, Border.BackgroundProperty, ChromeStyle.StageBrushKey);
        Children.Add(backdrop);
        Children.Add(new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = layout,
        });
        Apply();
    }

    /// <summary>Gets or sets the size of the preview.</summary>
    public PreviewSize Size
    {
        get;
        set
        {
            field = value;
            Apply();
        }
    } = PreviewSize.Fit;

    /// <summary>Gets or sets the zoom of the preview. 1 is the real size.</summary>
    public double Zoom
    {
        get;
        set
        {
            field = value;
            zoomed.LayoutTransform = value == 1 ? null : new ScaleTransform(value, value);
        }
    } = 1;

    private void Apply()
    {
        bool isFit = Size.Preset == PreviewSizePreset.Fit;
        if (isFit)
        {
            preview.ClearValue(WidthProperty);
            preview.ClearValue(HeightProperty);
        }
        else
        {
            preview.Width = Size.Width;
            preview.Height = Size.Height;
            sizeLabel.Text = string.Format(CultureInfo.InvariantCulture, "{0:0} × {1:0}", Size.Width, Size.Height);
        }

        sizeLabel.IsVisible = !isFit;
        backdrop.IsVisible = !isFit;
        card.BorderThickness = isFit ? default : new Thickness(1);
        card.BoxShadow = isFit ? default : ChromeStyle.CardShadow;
        layout.Margin = isFit ? default : new Thickness(ChromeStyle.SpacingExtraLarge);
        layout.HorizontalAlignment = isFit ? HorizontalAlignment.Stretch : HorizontalAlignment.Center;
        layout.VerticalAlignment = isFit ? VerticalAlignment.Stretch : VerticalAlignment.Center;
    }
}
