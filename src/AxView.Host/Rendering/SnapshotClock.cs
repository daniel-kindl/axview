using System.Reflection;

using Avalonia;
using Avalonia.Animation;

namespace AxView.Host.Rendering;

/// <summary>The animation time of one snapshot. It does not depend on the speed of the computer.</summary>
/// <remarks>
/// Without this clock, a snapshot shows an animation at a random time. Each run then gives another picture.
/// An Avalonia control gives its clock to its child controls, but the clock is internal in Avalonia 11 and 12. Thus the host uses reflection.
/// The clock does not change timers of the app.
/// </remarks>
internal sealed class SnapshotClock
{
    private const string ClockProperty = "Clock";
    private const string ClockType = "Avalonia.Animation.Clock";
    private const string PulseMethod = "Pulse";
    private const string StopMethod = "Stop";
    private const BindingFlags InstanceMethod = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DoNotWrapExceptions;

    private const int PulseCount = 11;

    // An endless animation usually takes some full seconds. Another step gives a time in the middle of it, where its parts show.
    private static readonly TimeSpan step = TimeSpan.FromMilliseconds(970);

    private readonly object clock;
    private readonly MethodInfo pulse;
    private TimeSpan time;

    private SnapshotClock(object clock, MethodInfo pulse)
    {
        this.clock = clock;
        this.pulse = pulse;
    }

    /// <summary>Gives the control and its later child controls a clock that stands still.</summary>
    /// <param name="root">The control. It must have no animated child controls yet.</param>
    /// <returns>Null when this Avalonia version has no such clock. The animations then use the usual time.</returns>
    public static SnapshotClock? Attach(Animatable root)
    {
        Type? type = typeof(Animatable).Assembly.GetType(ClockType);
        MethodInfo? pulse = type?.BaseType?.GetMethod(PulseMethod, InstanceMethod, [typeof(TimeSpan)]);
        MethodInfo? stop = type?.GetMethod(StopMethod, InstanceMethod, []);
        AvaloniaProperty? property = AvaloniaPropertyRegistry.Instance.FindRegistered(root, ClockProperty);
        if (type is null || pulse is null || stop is null || property is null || Activator.CreateInstance(type) is not object clock)
        {
            return null;
        }

        // A new clock follows the time of the app. The stop ends only that.
        _ = stop.Invoke(clock, InstanceMethod, null, null, null);
        _ = root.SetValue(property, clock);
        return new SnapshotClock(clock, pulse);
    }

    /// <summary>Moves the animations some seconds ahead. An entrance animation ends, and an endless one always stops at the same place.</summary>
    /// <remarks>An animation starts at the first step after its control shows.</remarks>
    public void Advance()
    {
        for (int i = 0; i < PulseCount; i++)
        {
            _ = pulse.Invoke(clock, InstanceMethod, null, [time], null);
            time += step;
        }
    }
}
