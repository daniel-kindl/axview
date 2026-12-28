using System.Text;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Diagnostics;
using Avalonia.Media;
using Avalonia.VisualTree;

using Visual = Avalonia.Visual;

namespace AxView.Host.Rendering;

/// <summary>What the user wrote for an element and the elements in it. It tells apart two elements of the same type.</summary>
/// <param name="Text">The types, names, classes and set values.</param>
/// <param name="IsExact">False when a value has no text, for example a picture. Then two different elements can have the same text.</param>
internal sealed record ElementMark(string Text, bool IsExact)
{
    /// <summary>Reads the mark of an element.</summary>
    /// <param name="visual">The element.</param>
    public static ElementMark Of(Visual visual)
    {
        StringBuilder text = new();
        bool isExact = true;
        Add(visual, text, ref isExact);
        return new ElementMark(text.ToString(), isExact);
    }

    private static void Add(Visual visual, StringBuilder text, ref bool isExact)
    {
        _ = text.Append(visual.GetType().FullName).Append('#').Append(visual.Name);
        if (visual.TemplatedParent is null)
        {
            // A class with a colon is a state, for example :pointerover.
            _ = text.AppendJoin('.', visual.Classes.Where(name => !name.StartsWith(':')));
            AddValues(visual, text, ref isExact);
        }

        _ = text.Append('[');
        foreach (Visual child in visual.GetVisualChildren())
        {
            Add(child, text, ref isExact);
        }

        _ = text.Append(']');
    }

    // A value of a style is not a part of the mark. A change of the style would change each element.
    private static void AddValues(Visual visual, StringBuilder text, ref bool isExact)
    {
        foreach (AvaloniaProperty property in AvaloniaPropertyRegistry.Instance.GetRegistered(visual).Where(property => !property.IsReadOnly))
        {
            if (property == StyledElement.NameProperty || visual.GetDiagnostic(property) is not { Priority: BindingPriority.LocalValue } set)
            {
                continue;
            }

            object? value = set.Value;
            _ = text.Append(';').Append(property.Name).Append('=').Append(ElementInspector.Text(value));
            if (value is string or ValueType)
            {
                _ = text.Append(value);
            }
            else if (value is not (null or ISolidColorBrush or Control))
            {
                isExact = false;
            }
        }
    }
}
