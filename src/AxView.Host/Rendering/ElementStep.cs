using Avalonia.VisualTree;

using Visual = Avalonia.Visual;

namespace AxView.Host.Rendering;

/// <summary>One step of an <see cref="ElementPath" />: from an element to one of its visual children.</summary>
/// <param name="Index">The index of the child.</param>
/// <param name="Marks">The marks of all children. See <see cref="ElementMark" />.</param>
internal sealed record ElementStep(int Index, IReadOnlyList<string> Marks)
{
    /// <summary>Gets the step to an element.</summary>
    /// <param name="child">The element.</param>
    /// <param name="parent">Its parent.</param>
    public static ElementStep To(Visual child, Visual parent) =>
        new(parent.GetVisualChildren().ToList().IndexOf(child), MarksOf(parent));

    /// <summary>Takes the step in a view that loaded again.</summary>
    /// <param name="parent">The parent in the new view.</param>
    /// <returns>The child, or null when it can be a different one.</returns>
    public Visual? FindIn(Visual parent)
    {
        IReadOnlyList<string> marks = MarksOf(parent);
        return marks.Count == Marks.Count && IsSame(marks) ? parent.GetVisualChildren().ElementAt(Index) : null;
    }

    private static IReadOnlyList<string> MarksOf(Visual parent) => [.. parent.GetVisualChildren().Select(ElementMark.Of)];

    // An edit changes one child. A move changes the places of two or more children. Two children with the same mark can have changed places.
    private bool IsSame(IReadOnlyList<string> marks)
    {
        int[] others = [.. Enumerable.Range(0, marks.Count).Where(index => index != Index)];
        return others.All(index => marks[index] != marks[Index] && Marks[index] != Marks[Index])
            && (marks[Index] == Marks[Index] || others.All(index => marks[index] == Marks[index]));
    }
}
