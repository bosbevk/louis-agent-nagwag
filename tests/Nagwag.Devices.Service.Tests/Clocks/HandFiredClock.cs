namespace Nagwag.Devices.Service.Tests.Clocks;

/// <summary>
/// A clock that stands still, whose timers fire only when a test fires them, one at a time and in the order it picks.
/// So two timers of one deadline, which a real clock fires in either order, are played in both.
/// </summary>
internal sealed class HandFiredClock : TimeProvider
{
    private readonly Lock _gate = new();
    private readonly List<HandFiredTimer> _timers = [];

    /// <summary>
    /// Fires the timer made at this place, counted from none, and comes back once its callback has. One that was let go
    /// does nothing.
    /// </summary>
    public void Fire(int place)
    {
        HandFiredTimer timer;
        lock (_gate)
            timer = _timers[place];
        timer.Fire();
    }

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new HandFiredTimer(callback, state);
        lock (_gate)
            _timers.Add(timer);
        return timer;
    }

    /// <summary>The steady time, which never moves.</summary>
    public override long GetTimestamp() => 0;

    /// <summary>One timer, which waits for the test whatever time it was set for.</summary>
    private sealed class HandFiredTimer(TimerCallback callback, object? state) : ITimer
    {
        private volatile bool _isLetGo;

        /// <summary>Calls back, unless it was let go.</summary>
        public void Fire()
        {
            if (!_isLetGo)
                callback(state);
        }

        /// <inheritdoc />
        public bool Change(TimeSpan dueTime, TimeSpan period) => !_isLetGo;

        /// <inheritdoc />
        public void Dispose() => _isLetGo = true;

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
