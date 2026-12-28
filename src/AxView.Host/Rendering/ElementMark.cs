using System.Text;

using Avalonia;
using Avalonia.Data;
using Avalonia.Diagnostics;
using Avalonia.VisualTree;

using Visual = Avalonia.Visual;

namespace AxView.Host.Rendering;

/// <summary>Writes what the user set for an element and the elements in it. It tells apart two elements of the same type.</summary>
/// <remarks>Two different elements can have the same mark, because some values have no text, for example a picture.</remarks>
internal static class ElementMark
{
    /// <summary>Reads the types, names, classes and set values of an element.</summary>
    /// <param name="visual">The element.</param>
    public static string Of(Visual visual)
    {
        StringBuilder text = new();
        Add(visual, text);
        return text.ToString();
    }

    private static void Add(Visual visual, StringBuilder text)
    {
        _ = text.Append(visual.GetType().FullName).Append('#').Append(visual.Name);
        if (visual.TemplatedParent is null)
        {
            // A class with a colon is a state, for example :pointerover.
            _ = text.AppendJoin('.', visual.Classes.Where(name => !name.StartsWith(':')));
            AddValues(visual, text);
        }

        _ = text.Append('[');
        foreach (Visual child in visual.GetVisualChildren())
        {
            Add(child, text);
        }

        _ = text.Append(']');
    }

    // A value of a style is not a part of the mark. A change of the style would change each element.
    private static void AddValues(Visual visual, StringBuilder text)
    {
        AvaloniaPropertyRegistry registry = AvaloniaPropertyRegistry.Instance;
        IEnumerable<AvaloniaProperty> properties = registry.GetRegistered(visual).Concat(registry.GetRegisteredAttached(visual.GetType()));
        foreach (AvaloniaProperty property in properties.Where(property => !property.IsReadOnly).Distinct())
        {
            if (property != StyledElement.NameProperty && visual.GetDiagnostic(property) is { Priority: BindingPriority.LocalValue } set)
            {
                _ = text.Append(';').Append(property.OwnerType.Name).Append('.').Append(property.Name).Append('=')
                    .Append(set.Value is string or ValueType ? set.Value : ElementInspector.Text(set.Value));
            }
        }
    }
}
