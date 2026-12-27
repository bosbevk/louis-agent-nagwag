namespace Nagwag.Testing.Clocks;

/// <summary>
/// A clock on which no timer ever comes, for a loop that a test wants there and never going round. It says when that
/// loop's own beat is let go, which is how such a loop is stopped.
/// </summary>
public sealed class SilentClock : TimeProvider
{
    private readonly TaskCompletionSource _beatLetGo = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Done once the beat of the loop on this clock is let go.</summary>
    public Task BeatLetGo => _beatLetGo.Task;

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        // A deadline comes once; what comes again and again is a loop's own beat.
        bool isABeat = period != Timeout.InfiniteTimeSpan;
        return new SilentTimer(isABeat ? _beatLetGo : null);
    }

    /// <summary>A timer that never comes. Letting go of a beat is told.</summary>
    private sealed class SilentTimer(TaskCompletionSource? letGo) : ITimer
    {
        /// <inheritdoc />
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        /// <inheritdoc />
        public void Dispose() => letGo?.TrySetResult();

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
