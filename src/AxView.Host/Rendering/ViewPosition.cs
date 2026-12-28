using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace AxView.Host.Rendering;

/// <summary>The place in a preview that the user looks at: the selected tabs and the scroll offsets.</summary>
/// <remarks>
/// Each load of the file makes a new view. The position moves the user to the same place in it.
/// It finds a control by its name, or by its place among the controls of the same type in the same tab.
/// A change of the file can thus move or remove it.
/// </remarks>
internal sealed class ViewPosition
{
    private readonly Control view;

    // What the user changed. After a load, the values wait here until their control shows. A hidden tab shows it later.
    private readonly Dictionary<string, int> tabs;
    private readonly Dictionary<string, Vector> offsets;

    // The place that the file itself gives, for each control that the preview showed.
    private readonly Dictionary<string, int> firstTabs = [];
    private readonly Dictionary<string, Vector> firstOffsets = [];

    /// <summary>Follows a new view. The user gets back to the place of the previous view after the first layout.</summary>
    /// <param name="view">The view. It is not on the screen yet.</param>
    /// <param name="previous">The position in the last view of the same file, or null. Call its <see cref="Save"/> first.</param>
    public ViewPosition(Control view, ViewPosition? previous)
    {
        this.view = view;

        // Do not keep the previous position. It would keep all earlier views in the memory.
        tabs = previous?.tabs ?? [];
        offsets = previous?.offsets ?? [];
        view.LayoutUpdated += OnLayout;
    }

    /// <summary>Remembers the place. Call it before another view replaces this view.</summary>
    /// <remarks>The other values still wait for a tab that the user did not open.</remarks>
    public void Save()
    {
        view.LayoutUpdated -= OnLayout;
        Dictionary<string, Control> controls = FindControls();
        foreach ((string key, SelectingItemsControl tab) in Find<SelectingItemsControl>(controls))
        {
            // A tab that the user did not select follows the file. Thus a new SelectedIndex in the file works.
            if (firstTabs.TryGetValue(key, out int first) && tab.SelectedIndex >= 0 && tab.SelectedIndex != first)
            {
                tabs[key] = tab.SelectedIndex;
            }
        }

        foreach ((string key, ScrollViewer viewer) in Find<ScrollViewer>(controls))
        {
            // A list can appear after the first layout, for example when its items are loaded.
            if (viewer.Offset != firstOffsets.GetValueOrDefault(key))
            {
                offsets[key] = viewer.Offset;
            }
        }
    }

    // The layout comes before the first frame. Thus the user does not see the first tab for a moment.
    private void OnLayout(object? sender, EventArgs e)
    {
        view.LayoutUpdated -= OnLayout;
        while (FollowNewTabs())
        {
            // The content of a tab can have other tabs. It needs a layout to show them.
            view.UpdateLayout();
        }

        ApplyOffsets();
    }

    // Selects the tab of the user in each tab control that the preview did not show before. Gives false when there is none.
    private bool FollowNewTabs()
    {
        bool hasNewTabs = false;
        foreach ((string key, SelectingItemsControl tab) in Find<SelectingItemsControl>(FindControls()))
        {
            if (!firstTabs.TryAdd(key, Math.Max(0, tab.SelectedIndex)))
            {
                continue;
            }

            hasNewTabs = true;
            if (tabs.Remove(key, out int index) && index < tab.ItemCount)
            {
                tab.SetCurrentValue(SelectingItemsControl.SelectedIndexProperty, index);
            }

            // The event of a list in the tab also comes here.
            tab.SelectionChanged += (_, e) => WaitForLayout(isTabChange: ReferenceEquals(e.Source, tab));
        }

        return hasNewTabs;
    }

    private void WaitForLayout(bool isTabChange)
    {
        if (isTabChange)
        {
            view.LayoutUpdated -= OnLayout;
            view.LayoutUpdated += OnLayout;
        }
    }

    private void ApplyOffsets()
    {
        foreach ((string key, ScrollViewer viewer) in Find<ScrollViewer>(FindControls()))
        {
            if (TopLevel.GetTopLevel(viewer) is null)
            {
                continue;
            }

            _ = firstOffsets.TryAdd(key, viewer.Offset);
            if (offsets.TryGetValue(key, out Vector offset))
            {
                // A scroll viewer limits the offset to the size of its content.
                viewer.SetCurrentValue(ScrollViewer.OffsetProperty, offset);
                if (viewer.Offset == offset || viewer.Offset != default)
                {
                    _ = offsets.Remove(key);
                }
            }
        }
    }

    private static IEnumerable<(string Key, TControl Control)> Find<TControl>(Dictionary<string, Control> controls)
        where TControl : Control =>
        controls.Where(item => item.Value is TControl).Select(item => (item.Key, (TControl)item.Value));

    // Gives the tab controls and the scroll viewers with their keys, also those in tabs that are not selected.
    private Dictionary<string, Control> FindControls()
    {
        Dictionary<string, Control> controls = [];
        AddControls(view, string.Empty, controls, [], []);
        return controls.Where(item => item.Value is TabControl or TabStrip or ScrollViewer).ToDictionary(item => item.Key, item => item.Value);
    }

    // The key of a control has the keys of the lists and the tabs around it. Thus a scroll viewer of a removed tab is not mixed up with
    // another one, and the number of items that a list shows does not change the keys of other controls.
    private static void AddControls(
        object node, string parentKey, Dictionary<string, Control> controls, Dictionary<string, int> counts, HashSet<object> visited)
    {
        if (!visited.Add(node))
        {
            return;
        }

        string key = parentKey;
        if (node is Control control and (ItemsControl or TabItem or ScrollViewer))
        {
            // The scroll viewer of a list and those of its items can have the same name. The type of the list makes the difference.
            string name = $"{parentKey}/{control.TemplatedParent?.GetType().Name}>{control.GetType().Name}#{control.Name}";
            int index = counts.GetValueOrDefault(name);
            counts[name] = index + 1;
            controls.Add($"{name}[{index}]", control);
            key = control is ScrollViewer ? parentKey : $"{name}[{index}]";
        }

        // The logical tree has the content of each tab, always in the same order. Thus it comes first.
        // Only the visual tree has the scroll viewer of a control template, for example of a list.
        IEnumerable<object> logicalChildren = (node as ILogical)?.GetLogicalChildren() ?? [];
        IEnumerable<object> visualChildren = (node as Visual)?.GetVisualChildren() ?? [];
        foreach (object child in logicalChildren.OrderBy(child => child is not TabItem).Concat(visualChildren))
        {
            // The content of a tab from a template is not in its tab item. Only the selected tab has such content.
            string childKey = node is TabControl tabControl && child is not TabItem ? $"{key}@{tabControl.SelectedIndex}" : key;
            AddControls(child, childKey, controls, counts, visited);
        }
    }
}
