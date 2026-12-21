namespace Nagwag.Devices.Service.Tests.Health.TimedOut;

/// <summary>
/// A gate a pretend driver's call stops at while the test holds it, deaf to its token, as a driver stuck on its
/// hardware would be: by awaiting, or by blocking the thread that called it. Let go, the calls held go on, or fail.
/// </summary>
internal sealed class DriverHold
{
    private readonly Lock _gate = new();
    private TaskCompletionSource _open = Opened();
    private bool _blocksItsThread;
    private int _reached;

    /// <summary>How many calls have reached the gate so far, held or not.</summary>
    public int Reached => Volatile.Read(ref _reached);

    /// <summary>Holds every call from now on, by awaiting, or by blocking the thread that made it.</summary>
    public void Hold(bool blockingTheThread = false)
    {
        lock (_gate)
        {
            _open = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _blocksItsThread = blockingTheThread;
        }
    }

    /// <summary>Lets every call held go on, or fail with this, and lets later calls through.</summary>
    public void LetGo(Exception? failure = null)
    {
        TaskCompletionSource open;
        lock (_gate)
            open = _open;

        if (failure is null)
            open.TrySetResult();
        else
            open.TrySetException(failure);
    }

    /// <summary>Passes the gate, now or once the test lets go, whatever the caller's token says.</summary>
    public Task PassAsync()
    {
        Interlocked.Increment(ref _reached);
        Task open;
        bool blocks;
        lock (_gate)
        {
            open = _open.Task;
            blocks = _blocksItsThread;
        }

        // A driver that blocks its caller's thread gives nothing back until it is let go.
        if (blocks)
            open.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing).GetAwaiter().GetResult();
        return open;
    }

    /// <summary>A gate already open.</summary>
    private static TaskCompletionSource Opened()
    {
        var open = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        open.SetResult();
        return open;
    }
}
