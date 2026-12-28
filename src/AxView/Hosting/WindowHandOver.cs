using AxView.Building;
using AxView.Protocol;
using AxView.Resolution;

namespace AxView.Hosting;

/// <summary>
/// Runs the preview hosts of a session one after the other, so that the user sees one window.
/// The window of a host stays open during the build, and closes when the window of the next host shows at the same place.
/// </summary>
/// <param name="hosts">Runs one host.</param>
/// <param name="buildDisplay">Shows a build when no window is open.</param>
internal sealed class WindowHandOver(IHostProcess hosts, IBuildDisplay buildDisplay) : IHostProcess, IBuildDisplay
{
    private RunningHost? waiting;
    private bool isRebuild;

    /// <inheritdoc />
    /// <remarks>The task ends when the host exits, or when it hands off and keeps its window open.</remarks>
    public async Task<int> RunAsync(PreviewTarget target, HostOptions options)
    {
        if (options.Mode != HostMode.Preview)
        {
            return await hosts.RunAsync(target, options);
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

            // The user can select another file of the same project during the build.
            if (isRebuild && shownFile is not null)
            {
                target = target with { AxamlPath = shownFile };
                options = options with { AxamlPath = shownFile };
            }
        }

        RunningHost next = new(name => hosts.RunAsync(target, options with { ChannelName = name }));
        _ = await Task.WhenAny(next.Shown, next.Exit);
        CloseWindow();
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
    public void CloseWindow()
    {
        waiting?.Close();
        waiting = null;
    }
}
