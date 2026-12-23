using Avalonia.Controls;
using Avalonia.Threading;

namespace AxView.Tests.Fixtures;

/// <summary>A control that posts a job that throws, the first time that it shows after <see cref="Reset"/>.</summary>
public sealed class FixturePostsErrorOnceControl : Control
{
    /// <summary>The text of the error.</summary>
    public const string Message = "First job failed.";

    private static bool hasPosted;

    public FixturePostsErrorOnceControl()
    {
        AttachedToVisualTree += (_, _) =>
        {
            if (!hasPosted)
            {
                hasPosted = true;
                Dispatcher.UIThread.Post(() => throw new InvalidOperationException(Message));
            }
        };
    }

    /// <summary>Makes the next control post the job.</summary>
    public static void Reset() => hasPosted = false;
}
