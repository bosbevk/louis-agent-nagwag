namespace Nagwag.Devices.Service.Tests.Clocks;

/// <summary>
/// A clock that stands still and can hold one caller while it reads the steady time, so a test sees whether another
/// call waits for that one. Its one timer fires only when a test fires it.
/// </summary>
internal sealed class HeldClock : TimeProvider, IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan Hold = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan AMoment = TimeSpan.FromMilliseconds(100);

    private readonly ManualResetEventSlim _isHeld = new();
    private readonly ManualResetEventSlim _letGo = new();
    private bool _holdsNext;
    private Action _fire = () => { };

    /// <summary>Does the timer's work, on the thread that asks.</summary>
    public void FireTimer() => _fire();

    /// <summary>
    /// Holds the first call in the middle, where it reads the clock, begins the second beside it, and says whether that
    /// one waited until the first was let go.
    /// </summary>
    public bool MakesWait(Action first, Action second)
    {
        Volatile.Write(ref _holdsNext, true);
        var held = Task.Run(first);
        Assert.That(_isHeld.Wait(Patience), Is.True, "the first call never read the clock");

        using var begun = new ManualResetEventSlim();
        var beside = Task.Run(() =>
        {
            begun.Set();
            second();
        });
        Assert.That(begun.Wait(Patience), Is.True, "the second call never began");

        // Only the first call's lock can keep the second from ending here.
        var waited = !beside.Wait(AMoment);
        _letGo.Set();
        Assert.That(Task.WaitAll([held, beside], Patience), Is.True, "the two calls never ended");
        return waited;
    }

    /// <summary>The steady time, which never moves, read by one caller only once the test lets it go.</summary>
    public override long GetTimestamp()
    {
        if (!Interlocked.Exchange(ref _holdsNext, false)) return 0;

        _isHeld.Set();
        _letGo.Wait(Hold);
        return 0;
    }

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        _fire = () => callback(state);
        return new StillTimer();
    }

    /// <summary>Lets the two signals go.</summary>
    public void Dispose()
    {
        _isHeld.Dispose();
        _letGo.Dispose();
    }

    /// <summary>A timer that never fires by itself.</summary>
    private sealed class StillTimer : ITimer
    {
        /// <inheritdoc />
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        /// <inheritdoc />
        public void Dispose()
        {
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
