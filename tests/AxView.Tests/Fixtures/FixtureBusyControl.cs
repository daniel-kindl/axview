using Avalonia.Controls;
using Avalonia.Threading;

namespace AxView.Tests.Fixtures;

/// <summary>A control that always has a job for the dispatcher while it shows. The dispatcher thus never does a background job.</summary>
public sealed class FixtureBusyControl : Control
{
    private bool isShown;

    public FixtureBusyControl()
    {
        AttachedToVisualTree += (_, _) =>
        {
            isShown = true;
            Repeat();
        };
        DetachedFromVisualTree += (_, _) => isShown = false;
    }

    private void Repeat()
    {
        if (isShown)
        {
            Dispatcher.UIThread.Post(Repeat, DispatcherPriority.Input);
        }
    }
}
