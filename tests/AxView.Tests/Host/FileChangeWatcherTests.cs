extern alias host;

using System.Reflection;

using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using AxView.Tests.Fixtures;

using host::AxView.Host.Catalog;

namespace AxView.Tests.Host;

public sealed class FileChangeWatcherTests
{
    private static readonly TimeSpan eventTime = TimeSpan.FromMilliseconds(300);

    // The headless session drops the dispatcher after each test. A late event of a watcher then made its own thread the owner of the
    // next dispatcher, and a random test failed (issue 61). Avalonia has no public method for the reset.
    [AvaloniaFact]
    public void Event_AfterTheDispatcherIsDropped_DoesNotTakeTheNextDispatcher()
    {
        using TempDir dir = new();
        string file = dir.Write("Main.axaml", "before");
        using FileChangeWatcher watcher = FileChangeWatcher.ForFile(file, () => { });
        MethodInfo reset = typeof(Dispatcher).GetMethod("ResetForUnitTests", BindingFlags.Static | BindingFlags.NonPublic)!;
        _ = reset.Invoke(null, null);

        File.WriteAllText(file, "after");
        Thread.Sleep(eventTime);

        Assert.True(Dispatcher.UIThread.CheckAccess());
    }
}
