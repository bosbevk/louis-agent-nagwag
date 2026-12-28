using Microsoft.Extensions.Time.Testing;

namespace Nagwag.Devices.Drivers.Tests.Clocks;

/// <summary>
/// A fake clock whose time of day can jump, as a board's does when it is set right, while its steady time and its
/// timers run on.
/// </summary>
internal class SteppedClock : FakeTimeProvider
{
    private TimeSpan _jumped;

    /// <summary>
    /// Waits until everybody who was due by now has been woken, for this much real time at most, and answers whether
    /// they were. A clock that was moved can still be waking them on another thread.
    /// </summary>
    public bool SeeEverybodyWoken(TimeSpan atMost)
    {
        // The clock wakes one after the other, by when each is due and then by when its timer was set. So one that is
        // due now and set only now comes last, as long as no single move goes over two beats of a timer that repeats:
        // such a timer is set again in this same moment, and either of the two may then come first.
        var woken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var last = CreateTimer(_ => woken.TrySetResult(), null, TimeSpan.Zero, Timeout.InfiniteTimeSpan);
        return woken.Task.Wait(atMost);
    }

    /// <summary>Moves the time of day by this much, back when it is negative, with no time passing.</summary>
    public void Jump(TimeSpan by) => _jumped += by;

    /// <summary>The time of day, with every jump so far.</summary>
    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _jumped;

    /// <summary>
    /// The steady time, which no jump touches; the fake would otherwise read it from the time of day.
    /// </summary>
    public override long GetTimestamp() => base.GetUtcNow().UtcTicks;
}
