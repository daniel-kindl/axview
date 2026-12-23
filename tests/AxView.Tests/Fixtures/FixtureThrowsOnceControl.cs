using Avalonia;
using Avalonia.Controls;

namespace AxView.Tests.Fixtures;

/// <summary>A control whose first layout after <see cref="Reset"/> throws. Each later layout is good.</summary>
public sealed class FixtureThrowsOnceControl : Control
{
    private static bool hasThrown;

    /// <summary>Makes the next layout throw.</summary>
    public static void Reset() => hasThrown = false;

    protected override Size MeasureOverride(Size availableSize)
    {
        if (!hasThrown)
        {
            hasThrown = true;
            throw new InvalidOperationException("First layout failed.");
        }

        return base.MeasureOverride(availableSize);
    }
}
