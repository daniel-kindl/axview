using AxView.Hosting;
using AxView.Protocol;
using AxView.Resolution;

namespace AxView.Tests.Fixtures;

/// <summary>Runs hosts that only talk to the launcher. The test plays the part of each host.</summary>
internal sealed class FakeWindowHosts : IHostProcess, IDisposable
{
    private readonly List<FakeWindowHost> hosts = [];
    private readonly SemaphoreSlim started = new(0);

    /// <summary>The hosts that started, in order.</summary>
    public IReadOnlyList<FakeWindowHost> Hosts => hosts;

    /// <inheritdoc />
    public Task<int> RunAsync(PreviewTarget target, HostOptions options)
    {
        FakeWindowHost host = new(options);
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
