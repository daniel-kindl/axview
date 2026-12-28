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
    private Dictionary<string, int> tabs;
    private readonly Dictionary<string, Vector> offsets;

    // The place that the file itself gives. Null before the first layout.
    private Dictionary<string, int>? firstTabs;
    private Dictionary<string, Vector> firstOffsets = [];

    /// <summary>Follows a new view. The user gets back to the place of the previous view after the first layout.</summary>
    /// <param name="view">The view. It is not on the screen yet.</param>
    /// <param name="previous">The position in the last view of the same file, or null. Call its <see cref="Save"/> first.</param>
    public ViewPosition(Control view, ViewPosition? previous)
    {
        this.view = view;

        // Do not keep the previous position. It would keep all earlier views in the memory.
        tabs = previous?.tabs ?? [];
        offsets = previous?.offsets ?? [];
        view.LayoutUpdated += OnFirstLayout;
    }

    /// <summary>Remembers the place. Call it before another view replaces this view.</summary>
    public void Save()
    {
        view.LayoutUpdated -= OnFirstLayout;
        view.LayoutUpdated -= OnTabLayout;
        if (firstTabs is null)
        {
            // The user did not see this view. For example, two saves came at almost the same time.
            return;
        }

        // A tab that the user did not select follows the file. Thus a new SelectedIndex in the file works.
        Dictionary<string, Control> controls = FindControls();
        tabs = Find<SelectingItemsControl>(controls)
            .Where(tab => tab.Control.SelectedIndex >= 0 && tab.Control.SelectedIndex != firstTabs.GetValueOrDefault(tab.Key))
            .ToDictionary(tab => tab.Key, tab => tab.Control.SelectedIndex);

        // The other offsets still wait for a tab that the user did not open.
        foreach ((string key, ScrollViewer viewer) in Find<ScrollViewer>(controls))
        {
            if (viewer.Offset != firstOffsets.GetValueOrDefault(key))
            {
                offsets[key] = viewer.Offset;
            }
        }
    }

    // The layout comes before the first frame. Thus the user does not see the first tab for a moment.
    private void OnFirstLayout(object? sender, EventArgs e)
    {
        view.LayoutUpdated -= OnFirstLayout;
        Dictionary<string, Control> controls = FindControls();
        firstTabs = Find<SelectingItemsControl>(controls).ToDictionary(tab => tab.Key, tab => Math.Max(0, tab.Control.SelectedIndex));
        firstOffsets = Find<ScrollViewer>(controls).ToDictionary(viewer => viewer.Key, viewer => viewer.Control.Offset);
        foreach ((string key, SelectingItemsControl tab) in Find<SelectingItemsControl>(controls))
        {
            if (tabs.TryGetValue(key, out int index) && index < tab.ItemCount)
            {
                tab.SetCurrentValue(SelectingItemsControl.SelectedIndexProperty, index);
            }

            tab.SelectionChanged += (_, _) => WaitForTabLayout();
        }

        ApplyOffsets();
    }

    private void WaitForTabLayout()
    {
        view.LayoutUpdated -= OnTabLayout;
        view.LayoutUpdated += OnTabLayout;
    }

    private void OnTabLayout(object? sender, EventArgs e)
    {
        view.LayoutUpdated -= OnTabLayout;
        ApplyOffsets();
    }

    private void ApplyOffsets()
    {
        if (offsets.Count == 0)
        {
            return;
        }

        // The content of the tabs and its size need a layout. A scroll viewer limits the offset to that size.
        view.UpdateLayout();
        foreach ((string key, ScrollViewer viewer) in Find<ScrollViewer>(FindControls()))
        {
            if (TopLevel.GetTopLevel(viewer) is not null && offsets.TryGetValue(key, out Vector offset))
            {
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
        AddControls(view, string.Empty, controls, []);
        return controls;
    }

    // The key of a control has the keys of the tabs around it. Thus a scroll viewer of a removed tab is not mixed up with another one.
    private static void AddControls(object node, string parentKey, Dictionary<string, Control> controls, HashSet<object> visited)
    {
        if (!visited.Add(node))
        {
            return;
        }

        string key = parentKey;
        if (node is Control control and (TabControl or TabStrip or TabItem or ScrollViewer))
        {
            string name = $"{parentKey}/{control.GetType().Name}#{control.Name}";
            int index = 0;
            while (!controls.TryAdd($"{name}[{index}]", control))
            {
                index++;
            }

            key = control is ScrollViewer ? parentKey : $"{name}[{index}]";
        }

        // The logical tree has the content of each tab, always in the same order. Thus it comes first.
        // Only the visual tree has the scroll viewer of a control template, for example of a list.
        foreach (ILogical child in (node as ILogical)?.GetLogicalChildren() ?? [])
        {
            AddControls(child, key, controls, visited);
        }

        foreach (Visual child in (node as Visual)?.GetVisualChildren() ?? [])
        {
            AddControls(child, key, controls, visited);
        }
    }
}
