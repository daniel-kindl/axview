using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;

using AxView.Host.Rendering;
using AxView.Host.Startup;
using AxView.Protocol;

namespace AxView.Host.UI;

/// <summary>Shows only the preview of one file or one control, with no AxView chrome. A snapshot captures only the preview.</summary>
[SuppressMessage("Design", "CA1001", Justification = "OnClosed disposes the preview. A window has no Dispose.")]
internal sealed class SnapshotWindow : Window
{
    /// <summary>The width of a snapshot without a size.</summary>
    public const double DefaultWidth = 1280;

    private const double DefaultHeight = 800;
    private const double ScreenDpi = 96;

    // The window size is a number of screen pixels. A screen scale can thus change it by a part of a pixel.
    private const double SizeTolerance = 2;

    private readonly PreviewScope scope;
    private readonly SnapshotClock? clock;
    private readonly LivePreview? livePreview;
    private readonly bool isFullSize;
    private Size requestedSize = new(DefaultWidth, DefaultHeight);

    /// <summary>Loads the file and shows its preview.</summary>
    /// <param name="renderer">The renderer of the project.</param>
    /// <param name="axamlPath">The AXAML file to capture.</param>
    /// <param name="target">The styles of the target app. The window becomes their owner.</param>
    /// <param name="viewModelType">The type of the root DataContext, or null to use the DataContext from the XAML.</param>
    public SnapshotWindow(PreviewRenderer renderer, string axamlPath, AppStylesCopy target, Type? viewModelType = null)
        : this(target)
    {
        livePreview = new LivePreview(renderer);
        livePreview.Changed += (_, _) => scope.Content = livePreview.View;
        livePreview.Show(axamlPath, viewModelType);
    }

    /// <summary>Shows a control, for example the control gallery. The snapshot has the full size of the control.</summary>
    /// <param name="content">The control to capture.</param>
    /// <param name="target">The styles of the target app. The window becomes their owner.</param>
    public SnapshotWindow(Control content, AppStylesCopy target)
        : this(target)
    {
        isFullSize = true;
        scope.Content = content;
    }

    private SnapshotWindow(AppStylesCopy target)
    {
        Width = DefaultWidth;
        Height = DefaultHeight;

        // The window opens on the screen of the user. The mouse pointer can be over it, and must not change the look of a control.
        scope = new PreviewScope(target) { IsHitTestVisible = false };
        clock = SnapshotClock.Attach(scope);
        Content = scope;
        AddHandler(InputElement.GotFocusEvent, (_, e) => HasFocusedView |= !ReferenceEquals(e.Source, this), handledEventsToo: true);
    }

    /// <summary>Gets or sets the size of the snapshot. <see cref="PreviewSize.Fit"/> gives the default window size.</summary>
    /// <remarks>
    /// A control that has the full size ignores this value. The window also gets this size, because some views read the window size.
    /// The operating system can make the window smaller than the screen. The PNG keeps this size.
    /// </remarks>
    public PreviewSize PreviewSize
    {
        get;
        set
        {
            field = value;
            bool isFit = value.Preset == PreviewSizePreset.Fit;
            requestedSize = isFit ? new Size(DefaultWidth, DefaultHeight) : new Size(value.Width, value.Height);
            Width = requestedSize.Width;
            Height = requestedSize.Height;
        }
    } = PreviewSize.Fit;

    /// <summary>Gets or sets a value that tells if the PNG has the size that the content needs.</summary>
    /// <remarks>
    /// The content gets the snapshot size as the available size. The PNG then has the desired size of the content.
    /// A control that has the full size ignores this value.
    /// </remarks>
    public bool FitsContent { get; set; }

    /// <summary>Gets a value that tells if a control of the preview got the focus.</summary>
    /// <remarks>Such a preview looks different when another window becomes active.</remarks>
    public bool HasFocusedView { get; private set; }

    /// <summary>Gets the size that the window had at the last <see cref="Save"/>, or null before it.</summary>
    public Size? SavedSize { get; private set; }

    /// <summary>Tells if the window had the size of a window without others at the last <see cref="Save"/>.</summary>
    /// <remarks>
    /// A tiling window manager makes the windows smaller when more of them are open. A small screen makes each window smaller, also a
    /// window without others.
    /// </remarks>
    /// <param name="singleSize">The size that a window without others got, or null when it is not known. Then only the requested size is good.</param>
    public bool HasSingleSize(Size? singleSize) =>
        SavedSize is Size saved && (IsNear(saved, requestedSize) || (singleSize is Size single && IsNear(saved, single)));

    /// <summary>Gets the preview of the file, or null when the load failed or the window shows a control.</summary>
    public Control? View => livePreview?.View;

    /// <summary>Gets the error of the load or of a dispatcher job, or null.</summary>
    public string? Error => livePreview?.Error;

    /// <summary>Gets the place of the load error in the AXAML file, or null when it is not known.</summary>
    public XamlLocation? ErrorLocation => livePreview?.ErrorLocation;

    /// <summary>Gets the layout problems of the view, or null before <see cref="CheckLayout"/>.</summary>
    public IReadOnlyList<LayoutFinding>? Findings { get; private set; }

    /// <summary>Gives the preview the variant of a theme.</summary>
    public void ShowTheme(PreviewTheme theme) => scope.ShowTheme(theme);

    /// <summary>Gives the preview the direction of a culture. Without a culture, the preview keeps the direction of the app.</summary>
    public void ShowCulture(string? culture)
    {
        if (culture is not null && CultureInfo.GetCultureInfo(culture).TextInfo.IsRightToLeft)
        {
            scope.ShowRightToLeft();
        }
    }

    /// <summary>Gets a value that tells if <see cref="AdvanceAnimations"/> works in this Avalonia version.</summary>
    public bool HasSnapshotClock => clock is not null;

    /// <summary>Moves the animations of the preview to their time in the snapshot.</summary>
    public void AdvanceAnimations() => clock?.Advance();

    /// <summary>Writes a PNG of the window. The text caret does not show, because it blinks. <see cref="Error"/> tells if the PNG shows the last good preview.</summary>
    /// <param name="pngPath">The path of the PNG.</param>
    public void Save(string pngPath)
    {
        foreach (TextPresenter text in this.GetVisualDescendants().OfType<TextPresenter>())
        {
            text.HideCaret();
        }

        Size clientSize = ClientSize;
        SavedSize = clientSize;
        Visual captured = this;
        if (isFullSize)
        {
            // The operating system limits a window to the screen size. Thus lay out the preview again at its full size.
            // The next layout pass gives the preview the window size again.
            scope.Measure(Size.Infinity);
            clientSize = new Size(Math.Max(clientSize.Width, scope.DesiredSize.Width), scope.DesiredSize.Height);
            scope.Arrange(new Rect(clientSize));
            captured = scope;
        }
        else if (FitsContent)
        {
            // Lay out the preview in the snapshot size. Then crop the PNG to the size that the content needs.
            Size available = PreviewSize.Preset == PreviewSizePreset.Fit ? clientSize : new Size(PreviewSize.Width, PreviewSize.Height);
            scope.Measure(available);
            clientSize = scope.DesiredSize;
            scope.Arrange(new Rect(clientSize));
            captured = scope;
        }
        else if (PreviewSize.Preset != PreviewSizePreset.Fit)
        {
            // The operating system limits a window to the screen size. Thus lay out the preview at the size, not the window.
            clientSize = new Size(PreviewSize.Width, PreviewSize.Height);
            scope.Measure(clientSize);
            scope.Arrange(new Rect(clientSize));
            captured = scope;
        }

        // Render one pixel for each device-independent pixel, at all screen scales. Thus the PNG has the requested size.
        // A bitmap DPI other than 96 on a scaled screen makes Avalonia 12 scale a part of the content two times.
        PixelSize size = new(Math.Max(1, (int)Math.Ceiling(clientSize.Width)), Math.Max(1, (int)Math.Ceiling(clientSize.Height)));
        using RenderTargetBitmap bitmap = new(size, new Vector(ScreenDpi, ScreenDpi));
        bitmap.Render(captured);
        bitmap.Save(pngPath);
    }

    /// <summary>Looks for layout problems in the layout of the last <see cref="Save"/>. A window without a view has none.</summary>
    public void CheckLayout()
    {
        if (View is not Control view)
        {
            return;
        }

        // Without a requested size, a view that is larger than the window has no layout problem.
        Rect viewport = new(scope.Bounds.Size);
        if ((PreviewSize.Preset == PreviewSizePreset.Fit) && view.TransformToVisual(scope) is Matrix transform)
        {
            viewport = viewport.Union(new Rect(view.Bounds.Size).TransformToAABB(transform));
        }

        Findings = LayoutCheck.Find(scope, view, viewport);
    }

    protected override void OnClosed(EventArgs e)
    {
        livePreview?.Dispose();
        base.OnClosed(e);
    }

    private static bool IsNear(Size first, Size second) =>
        Math.Abs(first.Width - second.Width) <= SizeTolerance && Math.Abs(first.Height - second.Height) <= SizeTolerance;
}
