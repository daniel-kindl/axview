using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace AxView.Host.Rendering;

/// <summary>The place in a preview that the user looks at: the selected tabs and the scroll offsets.</summary>
/// <remarks>
/// Each load of the file makes a new view. The position moves the user to the same place in it.
/// It finds a control by its name, or by its place among the controls of the same type. A change of the file can thus move or remove it.
/// </remarks>
internal sealed class ViewPosition
{
    private readonly Control view;
    private readonly ViewPosition? previous;

    // The tabs that the file itself selects.
    private Dictionary<string, int>? firstTabs;
    private Dictionary<string, int> tabs = [];
    private Dictionary<string, Vector> offsets = [];

    /// <summary>Follows a new view. The user gets back to the place of the previous view after the first layout.</summary>
    /// <param name="view">The view. It is not on the screen yet.</param>
    /// <param name="previous">The position in the last view of the same file, or null.</param>
    public ViewPosition(Control view, ViewPosition? previous)
    {
        this.view = view;
        this.previous = previous;
        view.LayoutUpdated += OnFirstLayout;
    }

    /// <summary>Remembers the place. Call it before another view replaces this view.</summary>
    public void Save()
    {
        if (firstTabs is null)
        {
            // The user did not see this view. For example, two saves came at almost the same time.
            tabs = previous?.tabs ?? [];
            offsets = previous?.offsets ?? [];
            view.LayoutUpdated -= OnFirstLayout;
            return;
        }

        // A tab that the user did not select follows the file. Thus a new SelectedIndex in the file works.
        tabs = FindTabs().Where(tab => tab.Value.SelectedIndex != firstTabs.GetValueOrDefault(tab.Key))
            .ToDictionary(tab => tab.Key, tab => tab.Value.SelectedIndex);
        offsets = FindScrollViewers().Where(viewer => viewer.Value.Offset != default)
            .ToDictionary(viewer => viewer.Key, viewer => viewer.Value.Offset);
    }

    // The layout comes before the first frame. Thus the user does not see the first tab for a moment.
    private void OnFirstLayout(object? sender, EventArgs e)
    {
        view.LayoutUpdated -= OnFirstLayout;
        Dictionary<string, SelectingItemsControl> newTabs = FindTabs();
        firstTabs = newTabs.ToDictionary(tab => tab.Key, tab => tab.Value.SelectedIndex);
        if (previous is null)
        {
            return;
        }

        foreach ((string key, int index) in previous.tabs)
        {
            if (newTabs.TryGetValue(key, out SelectingItemsControl? tab) && index < tab.ItemCount)
            {
                tab.SetCurrentValue(SelectingItemsControl.SelectedIndexProperty, index);
            }
        }

        // The content of the tabs and its size need a layout. A scroll viewer limits the offset to that size.
        view.UpdateLayout();
        Dictionary<string, ScrollViewer> viewers = FindScrollViewers();
        foreach ((string key, Vector offset) in previous.offsets)
        {
            if (viewers.TryGetValue(key, out ScrollViewer? viewer))
            {
                viewer.SetCurrentValue(ScrollViewer.OffsetProperty, offset);
            }
        }
    }

    // The logical tree also has the content of the tabs that are not selected.
    private Dictionary<string, SelectingItemsControl> FindTabs() =>
        ByKey(view.GetSelfAndLogicalDescendants().OfType<SelectingItemsControl>().Where(control => control is TabControl or TabStrip));

    // A control template can have a scroll viewer, for example the template of a list. It is only in the visual tree.
    private Dictionary<string, ScrollViewer> FindScrollViewers() => ByKey(view.GetSelfAndVisualDescendants().OfType<ScrollViewer>());

    private static Dictionary<string, TControl> ByKey<TControl>(IEnumerable<TControl> controls)
        where TControl : Control =>
        controls.GroupBy(control => $"{control.GetType().Name}#{control.Name}")
            .SelectMany(group => group.Select((control, index) => (Key: $"{group.Key}[{index}]", Control: control)))
            .ToDictionary(item => item.Key, item => item.Control);
}
