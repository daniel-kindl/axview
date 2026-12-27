using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.VisualTree;

namespace AxView.Host.Rendering;

/// <summary>Finds layout problems in a laid-out view: the <see cref="LayoutRule"/> values.</summary>
/// <remarks>
/// The check reads the visual tree, not the pixels. When it cannot know a value, it gives no finding:
/// <list type="bullet">
/// <item><description>A text on an image or a gradient has no contrast finding.</description></item>
/// <item><description>A disabled control has no contrast finding and no target finding. WCAG makes the same exceptions.</description></item>
/// <item><description>An input control in a control template has no finding, because the author of the view cannot change it.</description></item>
/// <item><description>The text that the user types in a <c>TextBox</c> has no finding, because the user can scroll it.</description></item>
/// <item><description>A text at an angle has no overlap finding.</description></item>
/// </list>
/// </remarks>
internal sealed class LayoutCheck
{
    // Layout rounding moves an edge by a part of a pixel.
    private const double EdgeTolerance = 1;

    // The line height has free space above and below the letters. A small vertical cut or overlap thus hides no letter.
    private const double LineCutTolerance = 0.15;
    private const double LineOverlapTolerance = 0.25;

    // WCAG 2.2: 1.4.3 Contrast (Minimum), and 2.5.8 Target Size (Minimum). 24 pixels are 18 points.
    private const double NormalTextContrast = 4.5;
    private const double LargeTextContrast = 3;
    private const double LargeFontSize = 24;
    private const double LargeBoldFontSize = 18.66;
    private const double MinimumTargetSide = 24;

    // A transform gives a size of 23.9999 for 24.
    private const double CalculationTolerance = 0.001;
    private const double MinimumOpacity = 0.01;
    private const double MinimumSlant = 0.001;
    private const int MaximumTextLength = 40;
    private const int Decimals = 1;

    private readonly Visual scope;
    private readonly Visual view;
    private readonly Point viewOrigin;
    private readonly List<PaintedText> texts = [];
    private readonly List<PaintedFill> fills = [];
    private readonly List<LayoutFinding> findings = [];
    private int order;

    private LayoutCheck(Visual scope, Visual view)
    {
        this.scope = scope;
        this.view = view;

        // A right-to-left view has its own origin at the right. The findings count from the left of the picture.
        viewOrigin = view.TransformToVisual(scope) is Matrix transform ? new Rect(view.Bounds.Size).TransformToAABB(transform).TopLeft : default;
    }

    /// <summary>Checks a view that has its layout.</summary>
    /// <param name="scope">A parent of the view that paints the background of the view.</param>
    /// <param name="view">The view to check.</param>
    /// <param name="viewport">The area that the user sees, relative to the scope.</param>
    /// <returns>The findings. The list is empty for a good view.</returns>
    public static IReadOnlyList<LayoutFinding> Find(Visual scope, Visual view, Rect viewport)
    {
        LayoutCheck check = new(scope, view);
        VisibleArea area = VisibleArea.Of(viewport);
        check.Visit(scope, new VisitState(area, area, Scroller: null, Opacity: 1, IsInView: false));
        check.CheckOverlaps();
        check.CheckContrasts();
        return check.findings;
    }

    private void Visit(Visual visual, VisitState parent)
    {
        VisitState state = parent with
        {
            Opacity = parent.Opacity * visual.Opacity,
            IsInView = parent.IsInView || ReferenceEquals(visual, view),
        };
        if (!visual.IsVisible || (state.Opacity < MinimumOpacity) || visual.TransformToVisual(scope) is not Matrix transform)
        {
            return;
        }

        Rect bounds = new Rect(visual.Bounds.Size).TransformToAABB(transform);
        bool isEmpty = (bounds.Width <= 0) || (bounds.Height <= 0);
        if (isEmpty && visual.ClipToBounds)
        {
            // For example, a closed pane. The author hides the content.
            return;
        }

        order++;
        if (!isEmpty)
        {
            AddFill(visual, bounds, state);
        }

        if (state.IsInView && !isEmpty)
        {
            if (visual is TextBlock block)
            {
                AddText(block, transform, state);
            }
            else if (IsInput(visual) && !CheckInput(visual, bounds, state.Reach))
            {
                // The finding of the control is also the finding of its content.
                return;
            }
        }

        if (visual.ClipToBounds)
        {
            state = state with { Reach = state.Reach.Limit(bounds), Shown = state.Shown.Limit(bounds) };
        }

        if (visual is ScrollContentPresenter presenter && (presenter.CanHorizontallyScroll || presenter.CanVerticallyScroll))
        {
            state = state with
            {
                Reach = state.Reach.Scroll(HiddenContent(presenter, transform)),
                Scroller = new ScrollArea(state.Scroller, bounds),
            };
        }

        // The sort is stable. Thus the children with the same index keep their order.
        foreach (Visual child in visual.GetVisualChildren().OrderBy(child => child.ZIndex))
        {
            Visit(child, state);
        }
    }

    // Gives the length of the content that is hidden at each side, relative to the scope.
    private static Thickness HiddenContent(ScrollContentPresenter presenter, Matrix transform)
    {
        // The content can scroll in units that are not pixels, for example in lines.
        bool hasUnknownUnits = presenter.Child is ILogicalScrollable { IsLogicalScrollEnabled: true };
        Size extent = hasUnknownUnits ? new Size(double.PositiveInfinity, double.PositiveInfinity) : presenter.Extent;
        Vector offset = presenter.Offset;
        double scaleX = Math.Abs(transform.M11);
        double scaleY = Math.Abs(transform.M22);
        double before = presenter.CanHorizontallyScroll ? offset.X * scaleX : 0;
        double after = presenter.CanHorizontallyScroll ? Math.Max(0, extent.Width - presenter.Viewport.Width - offset.X) * scaleX : 0;
        double above = presenter.CanVerticallyScroll ? offset.Y * scaleY : 0;
        double below = presenter.CanVerticallyScroll ? Math.Max(0, extent.Height - presenter.Viewport.Height - offset.Y) * scaleY : 0;

        // A right-to-left view has a mirror transform.
        return transform.M11 < 0 ? new Thickness(after, above, before, below) : new Thickness(before, above, after, below);
    }

    private static bool IsInput(Visual visual) =>
        visual is Button or ComboBox or TextBox or Slider or SplitButton or ListBoxItem or TabItem
            or NumericUpDown or CalendarDatePicker or DatePicker or TimePicker
        && ((Control)visual).TemplatedParent is null;

    // Gives false when the control is not fully in the area.
    private bool CheckInput(Visual visual, Rect bounds, VisibleArea area)
    {
        Rect visible = area.Cut(bounds);
        if ((bounds.Width - visible.Width > EdgeTolerance) || (bounds.Height - visible.Height > EdgeTolerance))
        {
            Add(LayoutRule.OutsideView, visual, bounds, null, OutsideMessage(visible));
            return false;
        }

        bool isSmall = Math.Min(bounds.Width, bounds.Height) < MinimumTargetSide - CalculationTolerance;
        if (isSmall && IsActive(visual))
        {
            Add(LayoutRule.SmallTarget, visual, bounds, null, $"The control is smaller than {MinimumTargetSide}x{MinimumTargetSide}.");
        }

        return true;
    }

    private void AddText(TextBlock block, Matrix transform, VisitState state)
    {
        string? text = block.Inlines is { Count: > 0 } inlines ? inlines.Text : block.Text;
        IReadOnlyList<TextLine> lines = block.TextLayout.TextLines;
        if (string.IsNullOrWhiteSpace(text) || (lines.Count == 0))
        {
            return;
        }

        Rect bounds = new Rect(block.Bounds.Size).TransformToAABB(transform);
        double left = lines.Min(line => line.Start);
        double right = lines.Max(line => line.Start + line.Width);
        double height = lines.Sum(line => line.Height);
        Rect textRect = new Rect(block.Padding.Left + left, block.Padding.Top, right - left, height).TransformToAABB(transform);
        Rect ownRect = block.ClipToBounds ? VisibleArea.Of(bounds).Cut(textRect) : textRect;
        Rect visible = state.Reach.Cut(ownRect);
        if ((visible.Width <= 0) || (visible.Height <= 0))
        {
            Add(LayoutRule.OutsideView, block, bounds, text, OutsideMessage(visible));
            return;
        }

        double scale = Math.Sqrt(Math.Abs(transform.GetDeterminant()));
        bool isCut = (textRect.Width - visible.Width > EdgeTolerance)
            || (textRect.Height - visible.Height > EdgeTolerance + (LineCutTolerance * lines[0].Height * scale))
            || HasLostLines(block, text, lines);
        if (isCut)
        {
            Add(LayoutRule.CutText, block, bounds, text, "A part of the text does not show.");
        }

        bool isSlanted = (Math.Abs(transform.M11 * transform.M12) + Math.Abs(transform.M21 * transform.M22)) > MinimumSlant;
        PaintedArea area = new(visible, state.Shown.Cut(ownRect), state.Scroller);
        List<PaintedArea> lineAreas = [];
        List<PaintedRun> runs = [];
        double top = block.Padding.Top;
        foreach (TextLine line in lines)
        {
            Point origin = new(block.Padding.Left, top);
            lineAreas.Add(PlaceOf(new Rect(line.Start, 0, line.Width, line.Height).Translate(origin)));
            runs.AddRange(line.GetTextBounds(line.FirstTextSourceIndex, line.Length)
                .SelectMany(part => part.TextRunBounds)
                .Select(part => new PaintedRun(part.TextRun, PlaceOf(part.Rectangle.Translate(origin)))));
            top += line.Height;
        }

        texts.Add(new PaintedText(block, text, area, lineAreas, runs, scale, isSlanted, state.Opacity, order));

        PaintedArea PlaceOf(Rect rect)
        {
            Rect place = rect.TransformToAABB(transform);
            Rect ownPlace = block.ClipToBounds ? VisibleArea.Of(bounds).Cut(place) : place;
            return new PaintedArea(state.Reach.Cut(ownPlace), state.Shown.Cut(ownPlace), state.Scroller);
        }
    }

    // The text layout has no lines below the maximum height.
    private static bool HasLostLines(TextBlock block, string text, IReadOnlyList<TextLine> lines)
    {
        bool isIntended = (block.MaxLines > 0) || lines.Any(line => line.HasCollapsed);
        TextLine last = lines[^1];
        return !isIntended && last.FirstTextSourceIndex + last.Length < text.TrimEnd().Length;
    }

    private void AddFill(Visual visual, Rect bounds, VisitState state)
    {
        PaintedArea area = new(state.Reach.Cut(bounds), state.Shown.Cut(bounds), state.Scroller);
        if (visual is Image or (Shape and not Rectangle))
        {
            fills.Add(new PaintedFill(area, null, order));
            return;
        }

        IBrush? brush = visual switch
        {
            Border border => border.Background,
            Panel panel => panel.Background,
            ContentPresenter presenter => presenter.Background,
            TextBlock block => block.Background,
            Rectangle rectangle => rectangle.Fill,
            _ => null,
        };
        if (brush is not null)
        {
            fills.Add(new PaintedFill(area, ColorOf(brush, state.Opacity), order));
        }
    }

    private static Color? ColorOf(IBrush? brush, double opacity) =>
        brush is ISolidColorBrush solid ? ColorContrast.Fade(solid.Color, solid.Opacity * opacity) : null;

    private void CheckOverlaps()
    {
        for (int i = 1; i < texts.Count; i++)
        {
            PaintedText upper = texts[i];
            PaintedText? lower = upper.IsSlanted ? null : texts.Take(i).FirstOrDefault(text => !text.IsSlanted && IsOverlap(text, upper));
            if (lower is not null)
            {
                Add(
                    LayoutRule.OverlappingText,
                    upper.Block,
                    upper.Area.Reach,
                    upper.Text,
                    $"The text is on the text '{Shorten(lower.Text)}' of {NameOf(lower.Block)}.");
            }
        }
    }

    private bool IsOverlap(PaintedText lower, PaintedText upper) =>
        !lower.Block.IsVisualAncestorOf(upper.Block)
        && lower.Area.Reach.Intersects(upper.Area.Reach)
        && lower.Lines.Any(lowerLine => upper.Lines.Any(upperLine => IsOverlap(lowerLine, upperLine, lower.Order)));

    // A fill above the lower text hides the overlap: it is between the texts, or above both.
    private bool IsOverlap(PaintedArea lower, PaintedArea upper, int lowerOrder)
    {
        // A text can move away from a text of a different scroll area. Then only the first view counts.
        bool isTogether = ReferenceEquals(lower.Scroller, upper.Scroller);
        Rect lowerArea = isTogether ? lower.Reach : lower.Shown;
        Rect upperArea = isTogether ? upper.Reach : upper.Shown;
        ScrollArea? scroller = isTogether ? upper.Scroller : null;
        Rect common = lowerArea.Intersect(upperArea);
        double lineHeight = Math.Min(lowerArea.Height, upperArea.Height);
        return (common.Width > EdgeTolerance)
            && (common.Height > LineOverlapTolerance * lineHeight)
            && !fills.Any(fill => fill.CanHide && (fill.Order > lowerOrder) && Covers(fill, common, scroller));
    }

    private void CheckContrasts()
    {
        foreach (PaintedText text in texts.Where(text => IsActive(text.Block)))
        {
            string? message = text.Runs
                .Select(run => ContrastProblem(run, text))
                .FirstOrDefault(problem => problem is not null);
            if (message is not null)
            {
                Add(LayoutRule.LowContrast, text.Block, text.Area.Reach, text.Text, message);
            }
        }
    }

    private string? ContrastProblem(PaintedRun run, PaintedText text)
    {
        PaintedArea area = run.Area;
        bool isHidden = (area.Reach.Width <= 0)
            || (area.Reach.Height <= 0)
            || fills.Any(fill => fill.CanHide && (fill.Order > text.Order) && Covers(fill, area.Reach, area.Scroller));
        if (isHidden
            || BackgroundOf(area, text.Order) is not Color background
            || run.Run.Properties is not TextRunProperties properties
            || run.Run.Text.Span.IsWhiteSpace()
            || ColorOf(properties.ForegroundBrush, text.Opacity) is not Color color)
        {
            return null;
        }

        if (properties.BackgroundBrush is IBrush brush)
        {
            if (ColorOf(brush, text.Opacity) is not Color fill)
            {
                return null;
            }

            background = ColorContrast.Blend(fill, background);
        }

        double fontSize = properties.FontRenderingEmSize * text.Scale;
        bool isLarge = (fontSize >= LargeFontSize)
            || ((fontSize >= LargeBoldFontSize) && (properties.Typeface.Weight >= FontWeight.Bold));
        double needed = isLarge ? LargeTextContrast : NormalTextContrast;
        double ratio = ColorContrast.Ratio(ColorContrast.Blend(color, background), background);
        if (ratio >= needed)
        {
            return null;
        }

        // Round down. Else the message can show the needed value for a contrast that is too low.
        double shown = Math.Floor(ratio * 10) / 10;
        return string.Create(CultureInfo.InvariantCulture, $"The contrast is {shown:0.0}:1. The text needs {needed:0.0}:1.");
    }

    // Gives null when a fill with an unknown color is below the text, or when no opaque fill is below it.
    private Color? BackgroundOf(PaintedArea area, int order)
    {
        Color? background = null;
        foreach (PaintedFill fill in fills.Where(fill => (fill.Order <= order) && IsBehind(fill, area)))
        {
            if (fill.CanHide)
            {
                background = fill.Color;
            }
            else if (background is Color below && fill.Color is Color color)
            {
                background = ColorContrast.Blend(color, below);
            }
        }

        return background;
    }

    private static bool Covers(PaintedFill fill, Rect rect, ScrollArea? scroller)
    {
        (Rect area, Rect place) = fill.Compare(rect, scroller);
        return area.Inflate(EdgeTolerance).Contains(place);
    }

    private static bool IsBehind(PaintedFill fill, PaintedArea text)
    {
        (Rect area, Rect place) = fill.Compare(text.Reach, text.Scroller);
        return area.Contains(place.Center);
    }

    private static bool IsActive(Visual visual) => visual is not InputElement { IsEffectivelyEnabled: false };

    private void Add(LayoutRule rule, Visual visual, Rect bounds, string? text, string message) =>
        findings.Add(new LayoutFinding(
            rule,
            NameOf(visual),
            text is null ? null : Shorten(text),
            Math.Round(bounds.X - viewOrigin.X, Decimals),
            Math.Round(bounds.Y - viewOrigin.Y, Decimals),
            Math.Round(bounds.Width, Decimals),
            Math.Round(bounds.Height, Decimals),
            message));

    private static string OutsideMessage(Rect visible) =>
        (visible.Width <= 0) || (visible.Height <= 0)
            ? "The element does not show, and the user cannot scroll to it."
            : "A part of the control does not show, and the user cannot scroll to it.";

    private static string NameOf(Visual visual) =>
        string.IsNullOrEmpty(visual.Name) ? visual.GetType().Name : $"{visual.GetType().Name}#{visual.Name}";

    private static string Shorten(string text) =>
        text.Length <= MaximumTextLength
            ? text
            : $"{text[..(char.IsHighSurrogate(text[MaximumTextLength - 1]) ? MaximumTextLength - 1 : MaximumTextLength)]}…";
}
