using Microsoft.Extensions.Hosting;

namespace Nagwag.Bench.Testing.Stops;

/// <summary>
/// Has a host take no notice of a stop key. The program that holds the host hears it, with its own
/// <see cref="PersonsStop"/>, and lets the host go.
/// </summary>
public sealed class KeylessLifetime : IHostLifetime
{
    /// <summary>The host may start at once.</summary>
    public Task WaitForStartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Nothing was listened to, so nothing is let go.</summary>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
