using Avalonia;
using Avalonia.Input;

namespace AxView.Host.UI;

/// <summary>The command key of the platform: Ctrl, or Cmd on macOS.</summary>
internal static class CommandKey
{
    /// <summary>Gets the modifier of the command key.</summary>
    public static KeyModifiers Modifiers =>
        Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;
}
