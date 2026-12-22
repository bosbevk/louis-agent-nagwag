using Microsoft.Extensions.Time.Testing;

namespace Nagwag.Devices.Service.Tests.Clocks;

/// <summary>
/// A fake clock whose time of day can jump, as a device's does when it is set right, while its steady time and its
/// timers run on, and whose steady time can drift from its timers, so they fire early or late by it.
/// </summary>
internal sealed class SteppedClock : FakeTimeProvider
{
    private TimeSpan _jumped;
    private TimeSpan _drifted;

    /// <summary>Moves the time of day by this much, back when it is negative, with no time passing.</summary>
    public void Jump(TimeSpan by) => _jumped += by;

    /// <summary>Moves the steady time alone by this much, back when it is negative, and fires no timer.</summary>
    public void Drift(TimeSpan by) => _drifted += by;

    /// <summary>The time of day, with every jump so far.</summary>
    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _jumped;

    /// <summary>
    /// The steady time, with every drift so far, which no jump touches; the fake would otherwise read it from the time
    /// of day.
    /// </summary>
    public override long GetTimestamp() => (base.GetUtcNow() + _drifted).Ticks;
}
