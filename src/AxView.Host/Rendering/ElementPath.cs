using Avalonia.Controls;
using Avalonia.VisualTree;

using Visual = Avalonia.Visual;

namespace AxView.Host.Rendering;

/// <summary>The place of an element in its view. It finds the same element again after the view loads again.</summary>
/// <remarks>
/// A name that occurs one time finds the element also at another place. Without one, the element must be at the same place, and the
/// elements around it must show that the user did not move it. When this is not sure, there is no element.
/// </remarks>
/// <param name="Type">The type name of the element.</param>
/// <param name="Name">The name of the element, or null.</param>
/// <param name="IsOnlyName">True when no other element of the type has the name.</param>
/// <param name="Steps">The step into the visual children, from the view to the element.</param>
internal sealed record ElementPath(string Type, string? Name, bool IsOnlyName, IReadOnlyList<ElementStep> Steps)
{
    /// <summary>Gets the place of an element.</summary>
    /// <param name="root">The view.</param>
    /// <param name="element">The element.</param>
    /// <returns>The place, or null when the element is not in the view.</returns>
    public static ElementPath? Of(Control root, Control element)
    {
        List<ElementStep> steps = [];
        Visual current = element;
        while (current != root)
        {
            if (current.GetVisualParent() is not Visual parent)
            {
                return null;
            }

            steps.Insert(0, ElementStep.To(current, parent));
            current = parent;
        }

        string? name = string.IsNullOrEmpty(element.Name) ? null : element.Name;
        ElementPath path = new(element.GetType().Name, name, false, steps);
        return path with { IsOnlyName = name is not null && path.FindByName(root) is not null };
    }

    /// <summary>Finds the element in a view.</summary>
    /// <param name="root">The view. It needs a layout, because the path goes through the templates.</param>
    /// <returns>The element, or null when the search is not sure.</returns>
    public Control? FindIn(Control root) => (IsOnlyName ? FindByName(root) : null) ?? FindAtPlace(root);

    // An item template can make many elements with the same name.
    private Control? FindByName(Control root)
    {
        Control[] named = [.. root.GetSelfAndVisualDescendants().OfType<Control>().Where(IsMatch).Take(2)];
        return named.Length == 1 ? named[0] : null;
    }

    private Control? FindAtPlace(Control root)
    {
        Visual? current = root;
        foreach (ElementStep step in Steps)
        {
            current = step.FindIn(current);
            if (current is null)
            {
                return null;
            }
        }

        return current is Control control && IsMatch(control) ? control : null;
    }

    private bool IsMatch(Control control) =>
        control.GetType().Name == Type && (Name is null ? string.IsNullOrEmpty(control.Name) : control.Name == Name);
}
