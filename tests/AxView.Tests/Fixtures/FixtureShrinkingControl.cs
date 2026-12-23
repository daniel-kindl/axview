using Avalonia.Controls;

namespace AxView.Tests.Fixtures;

/// <summary>A control that makes its window smaller, as a tiling window manager or a small screen does.</summary>
public sealed class FixtureShrinkingControl : Control
{
    /// <summary>The width and the height that a window gets.</summary>
    public const double SmallSide = 200;

    private static int remaining;

    public FixtureShrinkingControl()
    {
        Loaded += (_, _) =>
        {
            if ((remaining > 0) && (TopLevel.GetTopLevel(this) is Window window))
            {
                remaining--;
                window.Width = SmallSide;
                window.Height = SmallSide;
            }
        };
    }

    /// <summary>Sets the number of the next windows that get smaller.</summary>
    /// <param name="count">The number of windows.</param>
    public static void Shrink(int count) => remaining = count;
}
