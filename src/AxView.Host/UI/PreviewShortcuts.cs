using Avalonia.Input;

namespace AxView.Host.UI;

/// <summary>The keyboard shortcuts of the preview window.</summary>
/// <remarks>F5 needs no modifier. The other shortcuts use the command key of the platform: Ctrl, or Cmd on macOS.</remarks>
internal static class PreviewShortcuts
{
    /// <summary>Finds the command of a key press.</summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The pressed modifiers.</param>
    /// <param name="commandModifiers">The command key of the platform.</param>
    /// <returns>The command, or null when the keys have none.</returns>
    public static PreviewCommand? Find(Key key, KeyModifiers modifiers, KeyModifiers commandModifiers)
    {
        if (key == Key.F5 && modifiers == KeyModifiers.None)
        {
            return PreviewCommand.Reload;
        }

        // Many keyboards have the plus sign on Shift.
        if (key == Key.OemPlus && modifiers == (commandModifiers | KeyModifiers.Shift))
        {
            return PreviewCommand.ZoomIn;
        }

        return modifiers != commandModifiers
            ? null
            : key switch
            {
                Key.O => PreviewCommand.Open,
                Key.F => PreviewCommand.Filter,
                Key.B => PreviewCommand.ToggleSidebar,
                Key.T => PreviewCommand.ToggleStayOnTop,
                Key.I => PreviewCommand.ToggleInspect,
                Key.OemComma => PreviewCommand.ShowSettings,
                Key.OemPlus or Key.Add => PreviewCommand.ZoomIn,
                Key.OemMinus or Key.Subtract => PreviewCommand.ZoomOut,
                Key.D0 or Key.NumPad0 => PreviewCommand.ResetZoom,
                _ => null,
            };
    }
}
