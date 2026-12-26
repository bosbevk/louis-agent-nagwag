using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;

namespace Nagwag.Testing.Clocks;

/// <summary>
/// A clock a test moves, which knows the deadlines set on it that haven't been let go. A test that waits for them
/// before it moves the clock again never moves it past a call that is still at work.
/// </summary>
public sealed class DeadlineClock(DateTimeOffset start) : FakeTimeProvider(start)
{
    private readonly ConcurrentDictionary<Deadline, TimeSpan> _running = [];

    /// <summary>Whether a deadline this long is still kept, by a call that hasn't ended.</summary>
    public bool Runs(TimeSpan deadline) => _running.Any(kept => kept.Value == deadline);

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        // A deadline comes once; what comes again and again is a loop's own beat.
        if (period != Timeout.InfiniteTimeSpan)
            return base.CreateTimer(callback, state, dueTime, period);

        // Kept until it is let go, whether or not its time has come, since a call may run on past its deadline.
        var deadline = new Deadline(base.CreateTimer(callback, state, dueTime, period), _running);
        _running.TryAdd(deadline, dueTime);
        return deadline;
    }

    /// <summary>One deadline, which its clock forgets as it is let go.</summary>
    private sealed class Deadline(ITimer timer, ConcurrentDictionary<Deadline, TimeSpan> running) : ITimer
    {
        /// <inheritdoc />
        public bool Change(TimeSpan dueTime, TimeSpan period) => timer.Change(dueTime, period);

        /// <inheritdoc />
        public void Dispose()
        {
            timer.Dispose();
            running.TryRemove(this, out _);
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            await timer.DisposeAsync().ConfigureAwait(false);
            running.TryRemove(this, out _);
        }
    }
}
