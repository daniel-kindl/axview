using System.Runtime.CompilerServices;

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;

using AxView.Host.Rendering;
using AxView.Host.Startup;
using AxView.Protocol;

namespace AxView.Host;

internal static class Program
{
    // The start window has this class from the assembly name of the launcher. With the same class, a taskbar shows both windows as one app.
    private const string LauncherWindowClass = "axview";

    [STAThread]
    public static int Main(string[] args)
    {
        HostOptions options;
        try
        {
            options = HostOptions.Parse(args);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine($"axview-host: {ex.Message}");
            return (int)ExitReason.BadArguments;
        }

        // Register before any method that touches the loader is compiled.
        LoaderResolver.Register(options.LoaderPath);
        if (options.ChromeThemePath is not null)
        {
            LoaderResolver.Register(options.ChromeThemePath);
        }

        // The profile compiles methods that use the loader, on other threads. Thus start it after the registrations.
        StartupProfile.Start(options.JitProfileDirectory);

        // Without an exit here, .NET stops the host with an unknown exit code and no report.
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                Environment.Exit(BackgroundErrors.ExitCodeOf(options, ex, Console.Error, PreviewApp.ExitCode));
            }
        };

        return Run(options);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Run(HostOptions options)
    {
        List<string> extensions = [];
        AppBuilder builder = AppBuilder.Configure(() => new PreviewApp(options, extensions))
            .UsePlatformDetect()
            .With(new X11PlatformOptions { WmClass = LauncherWindowClass })
            .LogToTrace();
        builder = BuilderExtensions.ApplyAvailable(builder, extensions);
        return HostLoop.Run(
            () => builder.StartWithClassicDesktopLifetime([]),
            ResumeLoop,
            ex => PreviewApp.IsLoopRunning && DispatcherErrors.TryHandle(ex));
    }

    // The lifetime stops only the loop that it started. Thus the exit of the app must stop this loop.
    private static int ResumeLoop()
    {
        using CancellationTokenSource stop = new();
        if (Application.Current?.ApplicationLifetime is IControlledApplicationLifetime lifetime)
        {
            void OnExit(object? sender, ControlledApplicationLifetimeExitEventArgs e) => stop.Cancel();

            lifetime.Exit += OnExit;
            try
            {
                Dispatcher.UIThread.MainLoop(stop.Token);
            }
            finally
            {
                lifetime.Exit -= OnExit;
            }
        }

        return PreviewApp.ExitCode ?? (int)ExitReason.RenderFailed;
    }
}
