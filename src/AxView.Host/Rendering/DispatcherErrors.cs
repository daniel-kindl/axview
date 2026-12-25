using System.Linq.Expressions;
using System.Reflection;

using Avalonia.Threading;

namespace AxView.Host.Rendering;

/// <summary>Catches exceptions that escape the UI thread's dispatcher.</summary>
/// <remarks>
/// Dispatcher.UnhandledException is not in Avalonia 11.0, which the host compiles against.
/// Newer 11.x runtimes have it, so the host binds to it by reflection.
/// Without the event, the exception leaves the main loop. The loop then calls <see cref="TryHandle"/>. See <see cref="Startup.HostLoop"/>.
/// </remarks>
internal static class DispatcherErrors
{
    // Only the UI thread uses the list.
    private static readonly List<Action<Exception>> loopHandlers = [];

    /// <summary>Calls the handler for each unhandled exception and marks the exception handled.</summary>
    /// <returns>An action that unsubscribes.</returns>
    public static Action Subscribe(Action<Exception> handler) => Subscribe(handler, typeof(Dispatcher).GetEvent("UnhandledException"));

    /// <summary>Calls the handler for each unhandled exception and marks the exception handled.</summary>
    /// <param name="handler">The handler.</param>
    /// <param name="info">The event of the dispatcher, or null when the runtime does not have it.</param>
    /// <returns>An action that unsubscribes.</returns>
    public static Action Subscribe(Action<Exception> handler, EventInfo? info)
    {
        Dispatcher dispatcher = Dispatcher.UIThread;
        Type? handlerType = info?.EventHandlerType;
        MethodInfo? invoke = handlerType?.GetMethod("Invoke");
        if (info is null || handlerType is null || invoke?.GetParameters() is not [_, { ParameterType: Type argsType }])
        {
            return SubscribeToLoop(handler);
        }

        PropertyInfo? exception = argsType.GetProperty("Exception");
        PropertyInfo? handled = argsType.GetProperty("Handled");
        if (exception is null || handled is null)
        {
            return SubscribeToLoop(handler);
        }

        ParameterExpression sender = Expression.Parameter(typeof(object));
        ParameterExpression args = Expression.Parameter(argsType);
        Delegate callback = Expression.Lambda(
            handlerType,
            Expression.Block(
                Expression.Assign(Expression.Property(args, handled), Expression.Constant(true)),
                Expression.Invoke(Expression.Constant(handler), Expression.Property(args, exception))),
            sender,
            args).Compile();

        info.AddEventHandler(dispatcher, callback);
        return () => info.RemoveEventHandler(dispatcher, callback);
    }

    /// <summary>Calls the handler for each exception that leaves the main loop.</summary>
    /// <param name="handler">The handler.</param>
    /// <returns>An action that unsubscribes.</returns>
    public static Action SubscribeToLoop(Action<Exception> handler)
    {
        loopHandlers.Add(handler);
        return () => loopHandlers.Remove(handler);
    }

    /// <summary>Gives an exception that left the main loop to the handlers of <see cref="SubscribeToLoop"/>.</summary>
    /// <param name="ex">The exception.</param>
    /// <returns>False when there is no handler.</returns>
    public static bool TryHandle(Exception ex)
    {
        // A handler can unsubscribe.
        Action<Exception>[] handlers = [.. loopHandlers];
        Array.ForEach(handlers, handler => handler(ex));
        return handlers.Length > 0;
    }
}
