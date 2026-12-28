using AxView.Building;
using AxView.Protocol;
using AxView.Resolution;

namespace AxView.Hosting;

/// <summary>
/// Runs the preview hosts of a session one after the other, so that the user sees one window.
/// The window of a host stays open during the build, and closes when the window of the next host shows at the same place.
/// </summary>
/// <param name="createHost">Makes the process of one host. The token stops it.</param>
/// <param name="buildDisplay">Shows a build when no window is open.</param>
internal sealed class WindowHandOver(Func<CancellationToken, IHostProcess> createHost, IBuildDisplay buildDisplay) : IHostProcess, IBuildDisplay
{
    private static readonly TimeSpan defaultShowLimit = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan defaultCloseLimit = TimeSpan.FromSeconds(5);

    private readonly List<Task> closing = [];
    private RunningHost? waiting;
    private bool isRebuild;

    /// <summary>Gets the longest time that the old window stays open for the next one. The next host can have no connection to the launcher.</summary>
    public TimeSpan ShowLimit { get; init; } = defaultShowLimit;

    /// <summary>Gets the longest time that an old host gets to exit. A host that hangs in app code does not close its window.</summary>
    public TimeSpan CloseLimit { get; init; } = defaultCloseLimit;

    /// <inheritdoc />
    public CancellationToken Closed => waiting is RunningHost host ? host.Closed : buildDisplay.Closed;

    /// <inheritdoc />
    /// <remarks>The task ends when the host exits, or when it hands off and keeps its window open.</remarks>
    public async Task<int> RunAsync(PreviewTarget target, HostOptions options)
    {
        if (options.Mode != HostMode.Preview)
        {
            return await createHost(CancellationToken.None).RunAsync(target, options);
        }

        if (waiting is RunningHost previous)
        {
            string? shownFile = await previous.PrepareAsync();
            if (previous.Exit.IsCompleted)
            {
                // The user closed the window during the build. This is the end of the session.
                waiting = null;
                return await previous.Exit;
            }

            // The user asked for the other project of a project switch. The dialog of the file can still have the focus.
            options = options with { ShowsInactive = isRebuild && previous.IsInactive };

            // The user can select another file of the same project during the build.
            if (isRebuild && shownFile is not null)
            {
                target = target with { AxamlPath = shownFile };
                options = options with { AxamlPath = shownFile };
            }
        }

        if (buildDisplay.Closed.IsCancellationRequested)
        {
            return 0;
        }

        // The user can close the window of the first build at any time. Without that window, a first host that hangs would stay out of sight.
        TimeSpan showLimit = waiting is null ? Timeout.InfiniteTimeSpan : ShowLimit;
        RunningHost next = new((name, stop) => createHost(stop).RunAsync(target, options with { ChannelName = name }));
        _ = await Task.WhenAny(next.Shown, next.Exit, Task.Delay(showLimit, buildDisplay.Closed));
        if (buildDisplay.Closed.IsCancellationRequested)
        {
            // The user closed the window of the first build. The preview must not open after that.
            await next.CloseAsync(TimeSpan.Zero);
            return 0;
        }

        StartClose();
        if (await Task.WhenAny(next.HandedOff, next.Exit) != next.HandedOff)
        {
            return await next.Exit;
        }

        waiting = next;
        int reason = await next.HandedOff;
        isRebuild = reason == (int)ExitReason.Rebuild;
        return reason;
    }

    /// <inheritdoc />
    public IBuildProgress Show(string appName) =>
        waiting is RunningHost host ? host.ShowBuild() : buildDisplay.Show(appName);

    /// <inheritdoc />
    public Task CloseWindowAsync()
    {
        StartClose();
        return Task.WhenAll(closing);
    }

    private void StartClose()
    {
        if (waiting is RunningHost host)
        {
            waiting = null;
            closing.Add(host.CloseAsync(CloseLimit));
        }

        buildDisplay.CloseWindow();
    }
}
