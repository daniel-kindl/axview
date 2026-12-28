using Avalonia.Controls;
using Avalonia.VisualTree;

using Visual = Avalonia.Visual;

namespace AxView.Host.Rendering;

/// <summary>The place of an element in its view. It finds the same element again after the view loads again.</summary>
/// <remarks>
/// A name finds the element also at another place. Without a name, the place must have the same number of siblings at each step.
/// Else the user added or removed an element, and the place can have a different one.
/// </remarks>
/// <param name="Type">The type name of the element.</param>
/// <param name="Name">The name of the element, or null.</param>
/// <param name="Steps">The index in the visual children and their number, for each step from the view to the element.</param>
internal sealed record ElementPath(string Type, string? Name, IReadOnlyList<(int Index, int Count)> Steps)
{
    /// <summary>Gets the place of an element.</summary>
    /// <param name="root">The view.</param>
    /// <param name="element">The element.</param>
    /// <returns>The place, or null when the element is not in the view.</returns>
    public static ElementPath? Of(Control root, Control element)
    {
        List<(int Index, int Count)> steps = [];
        Visual current = element;
        while (current != root)
        {
            if (current.GetVisualParent() is not Visual parent)
            {
                return null;
            }

            List<Visual> siblings = [.. parent.GetVisualChildren()];
            steps.Insert(0, (siblings.IndexOf(current), siblings.Count));
            current = parent;
        }

        return new ElementPath(element.GetType().Name, string.IsNullOrEmpty(element.Name) ? null : element.Name, steps);
    }

    /// <summary>Finds the element in a view.</summary>
    /// <param name="root">The view. It needs a layout, because the path goes through the templates.</param>
    /// <returns>The element, or null when the search is not sure.</returns>
    public Control? FindIn(Control root)
    {
        Control? atPlace = FindAtPlace(root);
        if (Name is null || atPlace is not null)
        {
            return atPlace;
        }

        // An item template can make many elements with the same name.
        Control[] named = [.. root.GetSelfAndVisualDescendants().OfType<Control>().Where(IsMatch).Take(2)];
        return named.Length == 1 ? named[0] : null;
    }

    private Control? FindAtPlace(Control root)
    {
        Visual current = root;
        foreach ((int index, int count) in Steps)
        {
            List<Visual> children = [.. current.GetVisualChildren()];
            if (children.Count != count)
            {
                return null;
            }

            current = children[index];
        }

        return current is Control control && IsMatch(control) ? control : null;
    }

    private bool IsMatch(Control control) =>
        control.GetType().Name == Type && (Name is null ? string.IsNullOrEmpty(control.Name) : control.Name == Name);
}
