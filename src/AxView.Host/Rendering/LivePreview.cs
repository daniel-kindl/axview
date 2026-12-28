using Avalonia.Controls;

using AxView.Host.Catalog;

namespace AxView.Host.Rendering;

/// <summary>Shows one AXAML file of the project. Loads it again each time the file changes on disk.</summary>
/// <remarks>
/// A failed load keeps the last good preview and gives the error.
/// A good load of the same file keeps the selected tabs and the scroll offsets. See <see cref="ViewPosition"/>.
/// An exception that escapes the dispatcher after a load, for example in layout or in a binding, also gives the error.
/// Each change of <see cref="View"/> or <see cref="Error"/> raises <see cref="Changed"/> on the UI thread.
/// </remarks>
internal sealed class LivePreview : IDisposable
{
    private readonly PreviewRenderer renderer;
    private readonly IChangedIncludes? includes;
    private readonly Action unsubscribeErrors;
    private FileChangeWatcher? watcher;
    private Type? viewModelType;
    private ViewPosition? position;

    /// <summary>Starts to catch the dispatcher errors. Call <see cref="Show"/> to show a file.</summary>
    /// <param name="renderer">The renderer of the project.</param>
    /// <param name="includes">Finds the include files that changed after the build. Null to use only the compiled includes.</param>
    public LivePreview(PreviewRenderer renderer, IChangedIncludes? includes = null)
    {
        this.renderer = renderer;
        this.includes = includes;
        unsubscribeErrors = DispatcherErrors.Subscribe(OnUnhandledException);
    }

    /// <summary>Occurs after a load or a dispatcher error.</summary>
    public event EventHandler? Changed;

    /// <summary>Gets the full path of the shown file. Empty before the first <see cref="Show"/>.</summary>
    public string FilePath { get; private set; } = string.Empty;

    /// <summary>Gets the last good preview of the shown file. Null when no load of the file succeeded.</summary>
    public Control? View { get; private set; }

    /// <summary>Gets a value that tells if <see cref="View"/> is the preview of a style or resource root.</summary>
    /// <remarks>Such a preview needs no DataContext.</remarks>
    public bool IsStylePreview { get; private set; }

    /// <summary>Gets the message of the most recent error. Null after a good load.</summary>
    public string? Error { get; private set; }

    /// <summary>Gets the place of <see cref="Error"/> in the AXAML file, or null when it is not known.</summary>
    public XamlLocation? ErrorLocation { get; private set; }

    /// <summary>Loads the file and watches it. Stops the watch of the previous file.</summary>
    /// <param name="path">An AXAML file of the project.</param>
    /// <param name="viewModelType">The type of the root DataContext, or null to use the DataContext from the XAML.</param>
    public void Show(string path, Type? viewModelType = null)
    {
        string fullPath = Path.GetFullPath(path);
        FilePath = fullPath;
        this.viewModelType = viewModelType;
        watcher?.Dispose();
        watcher = FileChangeWatcher.ForFile(fullPath, () => Load(fullPath));
        View = null;
        position = null;
        Load(fullPath);
    }

    /// <summary>Loads the shown file again with the same ViewModel. For example, after a change of the app styles.</summary>
    /// <remarks>A failed load keeps the last good preview.</remarks>
    public void Reload() => Load(FilePath);

    /// <summary>Stops the file watch and the dispatcher error handler.</summary>
    public void Dispose()
    {
        watcher?.Dispose();
        watcher = null;
        unsubscribeErrors();
    }

    private void Load(string path)
    {
        try
        {
            RenderedView rendered = renderer.Render(path, viewModelType, includes);
            position?.Save();
            position = new ViewPosition(rendered.Control, position);
            View = rendered.Control;
            IsStylePreview = rendered.IsStylePreview;
            Error = null;
            ErrorLocation = null;
        }
        catch (Exception ex)
        {
            // User XAML and its code can throw any exception. Keep the last good preview.
            SetError(ex);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnUnhandledException(Exception ex)
    {
        SetError(ex);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void SetError(Exception ex)
    {
        Error = ExceptionText.Describe(ex);
        ErrorLocation = XamlLocation.Find(ex);
    }
}
