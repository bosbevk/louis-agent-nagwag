using Microsoft.Extensions.Time.Testing;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;

/// <summary>
/// The bench's clock, which also keeps each one-shot timer it makes, such as a call's deadline, so a test can wait
/// until the driver has let a call's deadline go before it moves the clock.
/// </summary>
/// <remarks>
/// A test never moves the clock onto a deadline the driver may not yet have seen answered. A call a test lets go
/// answers on another thread, and <see cref="Task.WaitAsync(TimeSpan, TimeProvider)"/> lets its deadline go once the
/// driver has taken the answer and the pass it was in has run to its end, so a clock moved before that could time
/// out a call that did answer.
///
/// A tick runs its timers inline, before it returns, only while no other thread is inside the fake clock. A call a
/// test let go that reads the time, makes a timer or changes one enters the clock too, and then that thread runs the
/// tick's timers, maybe after the tick has returned; none is lost. So a test that ticks while a call it let go may
/// still be running waits before it asserts, with <see cref="LightsBench.EventuallyAsync"/>, or for a held call's
/// deadline as <see cref="LightsBench.PassAsync"/> does.
/// </remarks>
public sealed class BenchClock(DateTimeOffset start) : FakeTimeProvider(start)
{
    private readonly Lock _gate = new();
    private readonly List<WatchedTimer> _oneShots = [];

    /// <summary>How many one-shot timers have been made on this clock so far.</summary>
    public int OneShotTimersMade
    {
        get
        {
            lock (_gate)
                return _oneShots.Count;
        }
    }

    /// <summary>Makes the timer as the fake clock does, keeping each one-shot timer to watch.</summary>
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = base.CreateTimer(callback, state, dueTime, period);
        if (period != Timeout.InfiniteTimeSpan)
            return timer;

        var watched = new WatchedTimer(timer, dueTime);
        lock (_gate)
            _oneShots.Add(watched);
        return watched;
    }

    /// <summary>
    /// Waits for the first one-shot timer made since that count that is due after this long, or gives up after a
    /// while.
    /// </summary>
    public async Task<WatchedTimer?> OneShotMadeAsync(int since, TimeSpan dueTime, TimeSpan patience)
    {
        var until = DateTime.UtcNow + patience;
        while (DateTime.UtcNow < until)
        {
            if (FirstMade(since, dueTime) is { } made)
                return made;
            await Task.Delay(TimeSpan.FromMilliseconds(1));
        }

        return FirstMade(since, dueTime);
    }

    /// <summary>
    /// The first one-shot timer made since that count that is due after this long, if there is one yet.
    /// </summary>
    private WatchedTimer? FirstMade(int since, TimeSpan dueTime)
    {
        lock (_gate)
            return _oneShots.Skip(since).FirstOrDefault(timer => timer.DueTime == dueTime);
    }
}
