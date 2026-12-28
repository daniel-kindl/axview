using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

using AxView.Host.Rendering;

namespace AxView.Host.UI;

/// <summary>Lets the user select an element of the preview with a click, and shows it in the panel.</summary>
/// <remarks>
/// While the inspection is on, a click does not get to the view. The wheel does, so that the user can scroll.
/// A layout can move or change the element. Thus the inspector shows the element again after each layout.
/// </remarks>
internal sealed class PreviewInspector
{
    private readonly Control stage;
    private readonly PreviewScope scope;
    private readonly InspectOutline outline;
    private readonly InspectPanel panel;
    private Control? root;
    private Control? selected;
    private ElementPath? path;
    private string? shownFile;

    // The place of the pointer on the stage. Null when the pointer is not there.
    private Point? pointer;

    /// <summary>Watches the clicks on the stage.</summary>
    /// <param name="stage">The stage of the preview.</param>
    /// <param name="scope">The scope that holds the view.</param>
    /// <param name="outline">The layer over the stage.</param>
    /// <param name="panel">The panel for the values.</param>
    public PreviewInspector(Control stage, PreviewScope scope, InspectOutline outline, InspectPanel panel)
    {
        this.stage = stage;
        this.scope = scope;
        this.outline = outline;
        this.panel = panel;
        stage.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel);
        stage.AddHandler(InputElement.PointerMovedEvent, OnPointerMoved, RoutingStrategies.Tunnel);
        stage.PointerExited += (_, _) => ShowHover(null);
        stage.LayoutUpdated += (_, _) => Show();
    }

    /// <summary>Gets or sets whether a click selects an element. Off also clears the selection.</summary>
    public bool IsOn
    {
        get;
        set
        {
            field = value;
            Clear();
        }
    }

    /// <summary>Gets whether an element is selected.</summary>
    public bool HasSelection => path is not null;

    /// <summary>Removes the selection.</summary>
    public void Clear() => Select(null);

    /// <summary>Tells the inspector which file the preview shows. Another file clears the selection.</summary>
    /// <param name="file">The name of the file, or null for the control gallery.</param>
    /// <param name="isOtherItem">True when the user selected another item. False when the same item loaded again.</param>
    public void ShowFile(string? file, bool isOtherItem)
    {
        shownFile = file;
        if (isOtherItem)
        {
            Clear();
        }
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!IsOn || scope.Content is not Control view)
        {
            return;
        }

        // The stage then also gets the release. Without this, the view would get the release and a tap.
        e.Handled = true;
        e.Pointer.Capture(stage);
        Select(ElementInspector.Find(view, e.GetPosition(view)));
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e) => ShowHover(e.GetPosition(stage));

    private void ShowHover(Point? point)
    {
        pointer = point;
        Control? element = IsOn && point is Point place && scope.Content is Control view && stage.TranslatePoint(place, view) is Point inView
            ? ElementInspector.Find(view, inView)
            : null;

        // The selected element has its own frame.
        outline.ShowHover(element == selected ? null : element);
    }

    private void Select(Control? element)
    {
        root = scope.Content as Control;
        selected = element;
        path = element is null || root is null ? null : ElementPath.Of(root, element);
        Show();
    }

    // A load gives a new view. The same place in it has the same element, when the user changed only a value.
    private void Show()
    {
        if (path is not null && scope.Content is Control view && view != root)
        {
            root = view;
            selected = path.FindIn(view);

            // The next load compares with this view, not with the view of the click.
            path = selected is null ? null : ElementPath.Of(view, selected);
        }

        outline.Show(selected);
        panel.Show(selected, shownFile);

        // A layout or a scroll moves another element below the pointer.
        ShowHover(pointer);
    }
}
