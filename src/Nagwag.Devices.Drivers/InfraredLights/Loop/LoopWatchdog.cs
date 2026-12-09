namespace Nagwag.Devices.Drivers.InfraredLights.Loop;

/// <summary>
/// Watches the safety loop from outside it: every period it checks the last pass's stamp, and calls monitoring lost
/// when the stamp is older than the stale age or the loop has ended. It takes no turn and waits for no read, and it
/// measures age on the steady clock, so a wall clock set back can't keep a stalled loop fresh.
/// </summary>
/// <remarks>
/// Watchdog timer: a loop stuck behind a hung read or a held turn can't report its own stall, so a second timer, with
/// nothing to wait on, does it for the loop.
/// </remarks>
internal sealed class LoopWatchdog(TimeProvider time, TimeSpan staleAge, Func<bool> loopHasEnded, Action lose)
    : IDisposable
{
    private long _stamp;
    private ITimer? _timer;

    /// <summary>Whether the last pass is no older than the stale age, now.</summary>
    public bool IsFresh => time.GetElapsedTime(Interlocked.Read(ref _stamp)) <= staleAge;

    /// <summary>Marks a pass completed, as of the steady timestamp its read began at.</summary>
    public void Stamp(long readAt) => Interlocked.Exchange(ref _stamp, readAt);

    /// <summary>Starts checking every period.</summary>
    public void Start(TimeSpan period) => _timer = time.CreateTimer(_ => Check(), null, period, period);

    /// <summary>Stops checking.</summary>
    public void Dispose() => _timer?.Dispose();

    /// <summary>Calls monitoring lost if the loop has ended or its last pass is too old.</summary>
    private void Check()
    {
        if (loopHasEnded() || !IsFresh)
            lose();
    }
}
