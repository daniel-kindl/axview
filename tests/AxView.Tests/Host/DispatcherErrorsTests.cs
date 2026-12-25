extern alias host;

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
}
