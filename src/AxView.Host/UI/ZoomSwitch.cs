using System.Globalization;

using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;

using AxView.Chrome;
using AxView.Protocol;

namespace AxView.Host.UI;

/// <summary>Lets the user select the zoom of the preview. The mouse wheel with the command key also changes it.</summary>
/// <remarks>
/// The zoom changes only the picture. A size preset keeps its layout size.
/// In Fit, the preview gets the space that fills the stage at that zoom, as a page in a browser does.
/// </remarks>
internal sealed class ZoomSwitch : ComboBox
{
    private const double PercentPerUnit = 100;

    private static readonly IReadOnlyList<int> levels = [25, 50, 75, Settings.DefaultZoom, 125, 150, 200, 300, 400];

    private readonly PreviewStage target;

    // A touchpad sends many small parts of one wheel step.
    private double wheelSteps;

    /// <summary>Selects 100 % and listens to the mouse wheel of the stage.</summary>
    /// <param name="target">The stage of the preview.</param>
    public ZoomSwitch(PreviewStage target)
    {
        this.target = target;
        ItemsSource = levels;
        ItemTemplate = new FuncDataTemplate<int>((level, _) => new TextBlock
        {
            Text = string.Format(CultureInfo.InvariantCulture, "{0} %", level),
        });
        ToolTip.SetTip(this, "Preview zoom");
        AutomationProperties.SetName(this, "Preview zoom");
        Percent = Settings.DefaultZoom;
        SelectionChanged += (_, _) => Apply();

        // The stage gets the wheel before the preview. Else, a view that scrolls takes each wheel step.
        target.AddHandler(PointerWheelChangedEvent, OnTargetWheelChanged, RoutingStrategies.Tunnel);
    }

    /// <summary>Gets or sets the zoom in percent. The setter selects the nearest level.</summary>
    public int Percent
    {
        get => SelectedItem is int level ? level : Settings.DefaultZoom;
        set => SelectedItem = levels.MinBy(level => Math.Abs((long)level - value));
    }

    // A subclass has no control theme of its own. Use the ComboBox theme.
    protected override Type StyleKeyOverride => typeof(ComboBox);

    /// <summary>Selects a larger or a smaller level. The first and the last level stay.</summary>
    /// <param name="steps">The number of levels. A negative number makes the preview smaller.</param>
    public void Step(int steps) => SelectedIndex = Math.Clamp(SelectedIndex + steps, 0, levels.Count - 1);

    private void Apply() => target.Zoom = Percent / PercentPerUnit;

    private void OnTargetWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (e.KeyModifiers != CommandKey.Modifiers)
        {
            wheelSteps = 0;
            return;
        }

        e.Handled = true;
        wheelSteps += e.Delta.Y;
        int steps = (int)wheelSteps;
        if (steps != 0)
        {
            wheelSteps -= steps;
            Step(steps);
        }
    }
}
