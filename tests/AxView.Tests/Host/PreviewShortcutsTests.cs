extern alias host;

using Avalonia.Input;

using host::AxView.Host.UI;

namespace AxView.Tests.Host;

public sealed class PreviewShortcutsTests
{
    [Theory]
    [InlineData(Key.F5, KeyModifiers.None, nameof(PreviewCommand.Reload))]
    [InlineData(Key.O, KeyModifiers.Meta, nameof(PreviewCommand.Open))]
    [InlineData(Key.F, KeyModifiers.Meta, nameof(PreviewCommand.Filter))]
    [InlineData(Key.B, KeyModifiers.Meta, nameof(PreviewCommand.ToggleSidebar))]
    [InlineData(Key.T, KeyModifiers.Meta, nameof(PreviewCommand.ToggleStayOnTop))]
    [InlineData(Key.I, KeyModifiers.Meta, nameof(PreviewCommand.ToggleInspect))]
    [InlineData(Key.OemPlus, KeyModifiers.Meta, nameof(PreviewCommand.ZoomIn))]
    [InlineData(Key.OemPlus, KeyModifiers.Meta | KeyModifiers.Shift, nameof(PreviewCommand.ZoomIn))]
    [InlineData(Key.Add, KeyModifiers.Meta, nameof(PreviewCommand.ZoomIn))]
    [InlineData(Key.OemMinus, KeyModifiers.Meta, nameof(PreviewCommand.ZoomOut))]
    [InlineData(Key.Subtract, KeyModifiers.Meta, nameof(PreviewCommand.ZoomOut))]
    [InlineData(Key.D0, KeyModifiers.Meta, nameof(PreviewCommand.ResetZoom))]
    [InlineData(Key.NumPad0, KeyModifiers.Meta, nameof(PreviewCommand.ResetZoom))]
    [InlineData(Key.OemComma, KeyModifiers.Meta, nameof(PreviewCommand.ShowSettings))]
    [InlineData(Key.O, KeyModifiers.None, null)]
    [InlineData(Key.O, KeyModifiers.Control, null)]
    [InlineData(Key.O, KeyModifiers.Meta | KeyModifiers.Alt, null)]
    [InlineData(Key.F5, KeyModifiers.Meta, null)]
    public void Find_GivesTheCommandOfTheKeys(Key key, KeyModifiers modifiers, string? expected) =>
        Assert.Equal(expected, PreviewShortcuts.Find(key, modifiers, KeyModifiers.Meta)?.ToString());
}
