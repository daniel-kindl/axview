using Avalonia;
using Avalonia.Controls;

namespace AxView.Host.UI;

/// <summary>The sections of the <see cref="ControlGallery"/> in one column.</summary>
/// <remarks>The page never gets smaller than its widest section. Thus the <see cref="PreviewStage"/> can scroll to the last state of each control.</remarks>
internal sealed class GalleryPage : StackPanel
{
    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize.WithWidth(double.PositiveInfinity));
        MinWidth = size.Width;
        return size;
    }
}
