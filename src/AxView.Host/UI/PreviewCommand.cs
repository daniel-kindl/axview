namespace AxView.Host.UI;

/// <summary>An action of the preview window that has a keyboard shortcut. <see cref="PreviewShortcuts"/> gives the keys.</summary>
internal enum PreviewCommand
{
    /// <summary>Loads the shown item again.</summary>
    Reload,

    /// <summary>Asks for a file to open.</summary>
    Open,

    /// <summary>Puts the cursor in the filter of the file list.</summary>
    Filter,

    /// <summary>Collapses or expands the sidebar.</summary>
    ToggleSidebar,

    /// <summary>Keeps the window above the other windows, or stops that.</summary>
    ToggleStayOnTop,

    /// <summary>Starts or stops the inspection of the preview.</summary>
    ToggleInspect,

    /// <summary>Selects the next larger zoom.</summary>
    ZoomIn,

    /// <summary>Selects the next smaller zoom.</summary>
    ZoomOut,

    /// <summary>Shows the preview in its real size.</summary>
    ResetZoom,

    /// <summary>Shows the settings.</summary>
    ShowSettings,
}
