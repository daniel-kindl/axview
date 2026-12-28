using AxView.Hosting;
using AxView.Protocol;
using AxView.Resolution;

namespace AxView.Tests.Fixtures;

/// <summary>Runs hosts that only talk to the launcher. The test plays the part of each host.</summary>
internal sealed class FakeWindowHosts : IHostProcess, IDisposable
{
    private readonly List<FakeWindowHost> hosts = [];
    private readonly SemaphoreSlim started = new(0);
    private CancellationToken nextStop;

    /// <summary>The hosts that started, in order.</summary>
    public IReadOnlyList<FakeWindowHost> Hosts => hosts;

    /// <summary>Makes the process of the next host.</summary>
    /// <param name="stop">The token that stops the process.</param>
    public IHostProcess Create(CancellationToken stop)
    {
        nextStop = stop;
        return this;
    }

    /// <inheritdoc />
    public Task<int> RunAsync(PreviewTarget target, HostOptions options)
    {
        FakeWindowHost host = new(options, nextStop);
        hosts.Add(host);
        _ = started.Release();
        return host.Exit.Task;
    }

    /// <summary>Waits for the next host and connects it.</summary>
    public async Task<FakeWindowHost> NextAsync()
    {
        await started.WaitAsync().WaitAsync(FakeWindowHost.Limit);
        FakeWindowHost host = hosts[^1];
        await host.ConnectAsync();
        return host;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        started.Dispose();
        hosts.ForEach(host => host.Dispose());
    }
}
