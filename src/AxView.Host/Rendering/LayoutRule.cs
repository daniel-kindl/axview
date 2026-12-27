namespace AxView.Host.Rendering;

/// <summary>The rules of <see cref="LayoutCheck"/>.</summary>
/// <remarks>Scripts read these names in the report and in the summary. Do not rename a value.</remarks>
internal enum LayoutRule
{
    /// <summary>A part of a text does not show. A text with <c>TextTrimming</c> or <c>MaxLines</c> is good, because the author asks for the cut.</summary>
    CutText,

    /// <summary>A text or an input control is not fully in the view, and the user cannot scroll to it.</summary>
    OutsideView,

    /// <summary>Two texts are at the same place.</summary>
    OverlappingText,

    /// <summary>The contrast between a text and its background is less than WCAG 2.2 level AA needs.</summary>
    LowContrast,

    /// <summary>An input control is smaller than the smallest target of WCAG 2.2 level AA.</summary>
    SmallTarget,
}
