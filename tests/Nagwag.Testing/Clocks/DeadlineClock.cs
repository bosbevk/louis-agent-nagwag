using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Time.Testing;

namespace Nagwag.Testing.Clocks;

/// <summary>
/// A clock a test moves, which knows the deadlines set on it that haven't been let go. A test that waits for them
/// before it moves the clock again never moves it past a call that is still at work.
/// </summary>
public sealed class DeadlineClock(DateTimeOffset start) : FakeTimeProvider(start)
{
    private readonly ConcurrentDictionary<Deadline, TimeSpan> _running = [];
    private readonly ConcurrentDictionary<TimeSpan, int> _set = [];

    /// <summary>
    /// How often a deadline this long was set, those let go included, so a test can wait for a loop's next pause.
    /// </summary>
    public int CountSet(TimeSpan deadline) => _set.GetValueOrDefault(deadline);

    /// <summary>
    /// Whether a deadline this long is still kept, by a call that hasn't ended. One that .NET left behind after its
    /// wait ended counts no more.
    /// </summary>
    public bool Runs(TimeSpan deadline) =>
        _running.Any(kept => kept.Value == deadline && !kept.Key.IsLeftBehind());

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        // A deadline comes once; what comes again and again is a loop's own beat.
        if (period != Timeout.InfiniteTimeSpan)
            return base.CreateTimer(callback, state, dueTime, period);

        // Kept until it is let go, whether or not its time has come, since a call may run on past its deadline.
        // The timer of a task's bounded wait carries the wait itself.
        var deadline = new Deadline(base.CreateTimer(callback, state, dueTime, period), state as Task, _running);
        _running.TryAdd(deadline, dueTime);

        // Counted last, so a test that sees the count can move the clock and the deadline hears it.
        _set.AddOrUpdate(dueTime, 1, (_, count) => count + 1);
        return deadline;
    }

    /// <summary>One deadline, which its clock forgets as it is let go, and the wait it bounds, if any.</summary>
    private sealed class Deadline(ITimer timer, Task? wait, ConcurrentDictionary<Deadline, TimeSpan> running) : ITimer
    {
        /// <summary>
        /// How long, in real time, an ended wait has to let its timer go. It does so last, once whoever awaited it has
        /// gone on, so a deadline still kept for a moment after the end counts.
        /// </summary>
        private static readonly TimeSpan LettingGo = TimeSpan.FromMilliseconds(100);

        private long _seenEndedAt;

        /// <summary>
        /// Whether .NET will never let this timer go. <c>Task.WaitAsync</c> stores its timer and then looks whether the
        /// call has ended, with nothing that keeps the two in that order for another processor, so a call that ends on
        /// another thread in that very moment can miss the timer while the wait misses the end. On a real clock the
        /// timer just runs out and does nothing; on this one, held still, it would be kept for ever.
        /// </summary>
        public bool IsLeftBehind()
        {
            if (wait is not { IsCompleted: true })
                return false;

            var now = Stopwatch.GetTimestamp();
            var seenEndedAt = Interlocked.CompareExchange(ref _seenEndedAt, now, 0);
            return seenEndedAt != 0 && Stopwatch.GetElapsedTime(seenEndedAt, now) > LettingGo;
        }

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
