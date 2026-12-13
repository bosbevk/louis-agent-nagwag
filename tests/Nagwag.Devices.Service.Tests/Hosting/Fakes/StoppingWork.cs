using Microsoft.Extensions.Hosting;

namespace Nagwag.Devices.Service.Tests.Hosting.Fakes;

/// <summary>
/// Work that runs inside the service and does what the test tells it as the service stops, such as giving up when
/// its token is cancelled, the way .NET asks a hosted service to.
/// </summary>
public sealed class StoppingWork(Action<CancellationToken> onStop) : IHostedService
{
    /// <summary>Nothing to do as the service starts.</summary>
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Does what the test asked as the service stops.</summary>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        onStop(cancellationToken);
        return Task.CompletedTask;
    }
}
