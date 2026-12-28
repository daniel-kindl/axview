using Avalonia.Automation;
using Avalonia.Controls;

using AxView.Protocol;

namespace AxView.Host.UI;

/// <summary>Lets the user select the theme variant of the preview: Default, Light, or Dark.</summary>
/// <remarks>Default gives the preview the variant of the target app. The AxView chrome keeps its own variant.</remarks>
internal sealed class ThemeSwitch : ComboBox
{
    private readonly PreviewScope target;

    public ThemeSwitch(PreviewScope target)
    {
        this.target = target;
        ItemsSource = Enum.GetValues<PreviewTheme>();
        SelectedItem = PreviewTheme.Default;
        AutomationProperties.SetName(this, "Preview theme");
        SelectionChanged += (_, _) => Apply();
    }

    // A subclass has no control theme of its own. Use the ComboBox theme.
    protected override Type StyleKeyOverride => typeof(ComboBox);

    private void Apply() => target.ShowTheme(SelectedItem is PreviewTheme theme ? theme : PreviewTheme.Default);
}
