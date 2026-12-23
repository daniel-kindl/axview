using Avalonia.Controls;

namespace AxView.Tests.Fixtures;

/// <summary>A control that takes the focus when it shows.</summary>
public sealed class FixtureFocusedControl : TextBox
{
    public FixtureFocusedControl()
    {
        AttachedToVisualTree += (_, _) => Focus();
    }
}
