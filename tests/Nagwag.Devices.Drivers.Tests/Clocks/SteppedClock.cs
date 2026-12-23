using Microsoft.Extensions.Time.Testing;

namespace Nagwag.Devices.Drivers.Tests.Clocks;

/// <summary>
/// A fake clock whose time of day can jump, as a board's does when it is set right, while its steady time and its
/// timers run on.
/// </summary>
internal sealed class SteppedClock : FakeTimeProvider
{
    private TimeSpan _jumped;

    /// <summary>Moves the time of day by this much, back when it is negative, with no time passing.</summary>
    public void Jump(TimeSpan by) => _jumped += by;

    /// <summary>The time of day, with every jump so far.</summary>
    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _jumped;

    /// <summary>
    /// The steady time, which no jump touches; the fake would otherwise read it from the time of day.
    /// </summary>
    public override long GetTimestamp() => base.GetUtcNow().UtcTicks;
}
