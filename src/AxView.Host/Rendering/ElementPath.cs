using Avalonia.Controls;
using Avalonia.VisualTree;

using Visual = Avalonia.Visual;

namespace AxView.Host.Rendering;

/// <summary>The place of an element in its view. It finds the same element again after the view loads again.</summary>
/// <param name="Type">The type name of the element.</param>
/// <param name="Indexes">The index in the visual children for each step from the view to the element.</param>
internal sealed record ElementPath(string Type, IReadOnlyList<int> Indexes)
{
    /// <summary>Gets the place of an element.</summary>
    /// <param name="root">The view.</param>
    /// <param name="element">The element.</param>
    /// <returns>The place, or null when the element is not in the view.</returns>
    public static ElementPath? Of(Control root, Control element)
    {
        List<int> indexes = [];
        Visual current = element;
        while (current != root)
        {
            if (current.GetVisualParent() is not Visual parent)
            {
                return null;
            }

            indexes.Insert(0, parent.GetVisualChildren().ToList().IndexOf(current));
            current = parent;
        }

        return new ElementPath(element.GetType().Name, indexes);
    }

    /// <summary>Finds the element in a view.</summary>
    /// <param name="root">The view. It needs a layout, because the path goes through the templates.</param>
    /// <returns>The element, or null when the place has no element of the same type.</returns>
    public Control? FindIn(Control root)
    {
        Visual? current = root;
        foreach (int index in Indexes)
        {
            current = current?.GetVisualChildren().ElementAtOrDefault(index);
        }

        return current is Control control && control.GetType().Name == Type ? control : null;
    }
}
