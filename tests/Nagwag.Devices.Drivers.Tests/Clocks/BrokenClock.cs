using Microsoft.Extensions.Time.Testing;

namespace Nagwag.Devices.Drivers.Tests.Clocks;

/// <summary>
/// A fake clock that a test can break for one look at the steady time, which no part of a driver expects. Every other
/// thread, and every look after that one, gets the time as always.
/// </summary>
internal sealed class BrokenClock : FakeTimeProvider
{
    // No thread has the id 0, so it stands for none.
    private volatile int _breaksOn;

    /// <summary>Makes the next look on the thread that calls this throw.</summary>
    public void BreakOnThisThread() => _breaksOn = Environment.CurrentManagedThreadId;

    /// <summary>The steady time, unless this is the look that throws.</summary>
    public override long GetTimestamp()
    {
        if (_breaksOn != Environment.CurrentManagedThreadId) return base.GetTimestamp();

        _breaksOn = 0;
        throw new InvalidOperationException();
    }
}
