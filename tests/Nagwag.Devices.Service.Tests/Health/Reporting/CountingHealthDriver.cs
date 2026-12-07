using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Tests.Health.Reporting;

/// <summary>
/// A driver that answers every part it holds ok, at once, and counts how often it was asked, so a test can wait for
/// the next ask and count them all.
/// </summary>
internal sealed class CountingHealthDriver(params DevicePart[] parts) : IReportsHealth
{
    private readonly SemaphoreSlim _asks = new(0);
    private int _asked;

    /// <summary>How many checks the driver has been asked for so far.</summary>
    public int Asked => Volatile.Read(ref _asked);

    /// <summary>Counts the ask, and answers every part ok.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _asked);
        _asks.Release();

        IReadOnlyList<PartHealth> health = [.. parts.Select(PartHealth.Ok)];
        return Task.FromResult(health);
    }

    /// <summary>Waits for one more ask than the test has waited for so far, or gives up after a while.</summary>
    public Task<bool> WasAskedAsync(TimeSpan patience) => _asks.WaitAsync(patience);
}
