using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;

namespace AxView.Host.Rendering;

/// <summary>Finds one element of a laid-out view by its name or by its text.</summary>
internal static class ElementSearch
{
    private const int MaximumNames = 30;

    /// <summary>Finds the first element with the name. Without one, finds the first control that shows the text.</summary>
    /// <param name="root">The view. It needs a layout, because the search also finds the elements of templates.</param>
    /// <param name="nameOrText">The <c>x:Name</c> or the text.</param>
    /// <returns>The element, or null when the view has none.</returns>
    public static Control? Find(Visual root, string nameOrText)
    {
        List<Control> controls = [.. root.GetSelfAndVisualDescendants().OfType<Control>()];
        return controls.FirstOrDefault(control => control.Name == nameOrText)
            ?? (controls.FirstOrDefault(control => TextOf(control) == nameOrText) is Control shown ? OwnerOf(shown, root) : null);
    }

    // The text of a button can be a text block in its content. The button has the states, not the text block.
    private static Control OwnerOf(Control control, Visual root) =>
        control is not TextBlock
            ? control
            : control.GetVisualAncestors().TakeWhile(ancestor => ancestor != root).OfType<Control>()
                .FirstOrDefault(ancestor => ancestor.Focusable) ?? control;

    /// <summary>Gives an error message for an element that the view does not have. It lists the names that the view has.</summary>
    /// <param name="root">The view.</param>
    /// <param name="nameOrText">The name or the text of the search.</param>
    public static string DescribeMissing(Visual root, string nameOrText)
    {
        // The elements of a template are not elements of the file.
        string[] names = [.. root.GetSelfAndVisualDescendants()
            .OfType<Control>()
            .Where(control => control.TemplatedParent is null && !string.IsNullOrEmpty(control.Name))
            .Select(control => control.Name!)
            .Distinct(StringComparer.Ordinal)
            .Take(MaximumNames)];
        string known = names.Length == 0 ? "The view has no element with a name." : $"The names in the view are: {string.Join(", ", names)}.";
        return $"The view has no element with the name or the text '{nameOrText}'. {known}";
    }

    private static string? TextOf(Control control) =>
        control switch
        {
            HeaderedContentControl { Header: string header } => header,
            HeaderedItemsControl { Header: string header } => header,
            ContentControl { Content: string content } => content,
            TextBlock textBlock => textBlock.Text,
            TextBox textBox => textBox.Text,
            _ => null,
        };
}
