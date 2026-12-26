namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;

/// <summary>A caller's own way back to its thread, which counts how often it is asked for.</summary>
public sealed class CountingContext : SynchronizationContext
{
    private int _posts;

    /// <summary>How often work was sent back.</summary>
    public int Posts => Volatile.Read(ref _posts);

    /// <inheritdoc />
    public override void Post(SendOrPostCallback d, object? state)
    {
        Interlocked.Increment(ref _posts);
        base.Post(d, state);
    }
}
