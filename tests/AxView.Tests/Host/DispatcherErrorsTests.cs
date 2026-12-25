extern alias host;

using Avalonia.Headless.XUnit;

using host::AxView.Host.Rendering;

namespace AxView.Tests.Host;

public sealed class DispatcherErrorsTests
{
    [Fact]
    public void TryHandle_CallsEachHandlerUntilItUnsubscribes()
    {
        List<string> errors = [];
        Action unsubscribeFirst = DispatcherErrors.SubscribeToLoop(ex => errors.Add($"first {ex.Message}"));
        Action unsubscribeSecond = DispatcherErrors.SubscribeToLoop(ex => errors.Add($"second {ex.Message}"));

        bool isHandled = DispatcherErrors.TryHandle(new InvalidOperationException("a"));
        unsubscribeFirst();
        bool isHandledBySecond = DispatcherErrors.TryHandle(new InvalidOperationException("b"));
        unsubscribeSecond();

        Assert.True(isHandled);
        Assert.True(isHandledBySecond);
        Assert.False(DispatcherErrors.TryHandle(new InvalidOperationException("c")));
        Assert.Equal(["first a", "second a", "second b"], errors);
    }

    [AvaloniaFact]
    public void Subscribe_RuntimeWithoutTheEvent_GetsTheErrorsOfTheLoop()
    {
        List<string> errors = [];
        Action unsubscribe = DispatcherErrors.Subscribe(ex => errors.Add(ex.Message), info: null);

        bool isHandled = DispatcherErrors.TryHandle(new InvalidOperationException("a"));
        unsubscribe();

        Assert.True(isHandled);
        Assert.Equal(["a"], errors);
        Assert.False(DispatcherErrors.TryHandle(new InvalidOperationException("b")));
    }
}
