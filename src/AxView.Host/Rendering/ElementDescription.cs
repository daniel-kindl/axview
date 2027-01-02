using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AxView.Host.Rendering;

/// <summary>Collects the values of one element in groups: its layout, its look, its text, and its state.</summary>
/// <remarks>A value that the element does not have, or that has no effect, is not in the list. Thus each row tells something.</remarks>
/// <param name="element">The element.</param>
internal sealed class ElementDescription(Control element)
{
    private const string LayoutGroup = "Layout";
    private const string LookGroup = "Look";
    private const string TextGroup = "Text";
    private const string StateGroup = "Element";

    private readonly List<ElementDetail> details = [];

    /// <summary>Gives the values. The values of a group are together.</summary>
    public IReadOnlyList<ElementDetail> Collect()
    {
        AddLayout();
        AddPlaceInParent();
        AddLook();
        AddText();
        AddState();
        return details;
    }

    private void AddLayout()
    {
        Add(LayoutGroup, "Size", TextOfSize(element.Bounds.Width, element.Bounds.Height));
        if (element.MinWidth > 0 || element.MinHeight > 0)
        {
            Add(LayoutGroup, "Min size", TextOfSize(element.MinWidth, element.MinHeight));
        }

        if (double.IsFinite(element.MaxWidth) || double.IsFinite(element.MaxHeight))
        {
            Add(LayoutGroup, "Max size", TextOfSize(element.MaxWidth, element.MaxHeight));
        }

        Add(LayoutGroup, "Alignment", $"{element.HorizontalAlignment}, {element.VerticalAlignment}");
        if (Find("HorizontalContentAlignment") is HorizontalAlignment horizontal && Find("VerticalContentAlignment") is VerticalAlignment vertical)
        {
            Add(LayoutGroup, "Content", $"{horizontal}, {vertical}");
        }

        AddValue(LayoutGroup, "Margin", "Margin");
        AddValue(LayoutGroup, "Padding", "Padding");
        AddValue(LayoutGroup, "Orientation", "Orientation");
        AddChanged(LayoutGroup, "Spacing", "Spacing", 0.0);
    }

    // Only the panel around the element uses these values.
    private void AddPlaceInParent()
    {
        switch (element.Parent)
        {
            case Grid:
                Add(LayoutGroup, "Row", TextOfCell(Grid.GetRow(element), Grid.GetRowSpan(element)));
                Add(LayoutGroup, "Column", TextOfCell(Grid.GetColumn(element), Grid.GetColumnSpan(element)));
                break;
            case DockPanel:
                Add(LayoutGroup, "Dock", ElementInspector.Text(DockPanel.GetDock(element)));
                break;
            case Canvas:
                AddPlace("Left", Canvas.GetLeft(element));
                AddPlace("Top", Canvas.GetTop(element));
                AddPlace("Right", Canvas.GetRight(element));
                AddPlace("Bottom", Canvas.GetBottom(element));
                break;
            default:
                break;
        }
    }

    private void AddLook()
    {
        AddValue(LookGroup, "Background", "Background");
        AddValue(LookGroup, "Foreground", "Foreground");
        AddValue(LookGroup, "Fill", "Fill");
        AddLine("Stroke", "Stroke", "StrokeThickness");
        AddLine("Border", "BorderBrush", "BorderThickness");
        AddValue(LookGroup, "Radius", "CornerRadius");
        AddChanged(LookGroup, "Opacity", "Opacity", 1.0);
    }

    private void AddText()
    {
        if (Find("FontFamily") is not FontFamily family)
        {
            return;
        }

        // The name of the default font of the system starts with a dollar sign.
        Add(TextGroup, "Font", family.Name.TrimStart('$'));
        AddValue(TextGroup, "Font size", "FontSize");
        AddValue(TextGroup, "Weight", "FontWeight");
        AddChanged(TextGroup, "Style", "FontStyle", FontStyle.Normal);
        AddChanged(TextGroup, "Line height", "LineHeight", double.NaN);
        AddValue(TextGroup, "Text align", "TextAlignment");
        AddValue(TextGroup, "Wrapping", "TextWrapping");
    }

    private void AddState()
    {
        // A class that starts with a colon is a state of the control, for example :pointerover.
        string[] classes = [.. element.Classes.Where(name => !name.StartsWith(':'))];
        if (classes.Length > 0)
        {
            Add(StateGroup, "Classes", string.Join(' ', classes));
        }

        if (!element.IsEffectivelyEnabled)
        {
            Add(StateGroup, "Enabled", "No");
        }

        if (element.DataContext is object context)
        {
            Add(StateGroup, "DataContext", context.GetType().Name);
        }
    }

    // A line without a brush or a thickness does not show. Its other value then tells nothing.
    private void AddLine(string label, string brushProperty, string thicknessProperty)
    {
        if (!TryFind(brushProperty, out object? brush) || Find(thicknessProperty) is not object thickness)
        {
            return;
        }

        if (brush is null || thickness is 0.0 || (thickness is Thickness sides && sides == default))
        {
            Add(LookGroup, label, ElementInspector.Text(null));
            return;
        }

        Add(LookGroup, label, ElementInspector.Text(brush), brush as IBrush);
        Add(LookGroup, $"{label} width", ElementInspector.Text(thickness));
    }

    private void AddPlace(string label, double distance)
    {
        if (!double.IsNaN(distance))
        {
            Add(LayoutGroup, label, ElementInspector.Text(distance));
        }
    }

    private void AddChanged(string group, string label, string property, object standard)
    {
        if (Find(property) is object value && !value.Equals(standard))
        {
            Add(group, label, ElementInspector.Text(value));
        }
    }

    private void AddValue(string group, string label, string property)
    {
        if (TryFind(property, out object? value))
        {
            Add(group, label, ElementInspector.Text(value), value as IBrush);
        }
    }

    private void Add(string group, string label, string value, IBrush? brush = null) => details.Add(new ElementDetail(group, label, value, brush));

    private object? Find(string name) => TryFind(name, out object? value) ? value : null;

    // Many control types have a property of their own with the same name. Thus the search uses the name.
    private bool TryFind(string name, out object? value)
    {
        AvaloniaProperty? property = AvaloniaPropertyRegistry.Instance.FindRegistered(element, name);
        value = property is null ? null : element.GetValue(property);
        return property is not null;
    }

    private static string TextOfCell(int index, int span) => span > 1 ? $"{index}, span {span}" : $"{index}";

    private static string TextOfSize(double width, double height) => $"{TextOfLength(width)} × {TextOfLength(height)}";

    private static string TextOfLength(double length) => ElementInspector.Text(double.IsFinite(length) ? length : null);
}
