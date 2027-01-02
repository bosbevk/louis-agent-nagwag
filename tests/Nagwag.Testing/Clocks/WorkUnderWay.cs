namespace Nagwag.Testing.Clocks;

/// <summary>
/// Knows whether anything a test started is still at work, on whichever thread. A test that moves a clock asks it
/// first, so a slow computer never has the time run on past an answer that is being worked on.
/// </summary>
/// <remarks>
/// It marks the flow of execution that .NET carries along with each task and each continuation. Work that waits for a
/// clock or for an answer has no thread and so counts as at rest. What waits for the disk does too.
/// </remarks>
public sealed class WorkUnderWay
{
    private readonly AsyncLocal<bool> _mark;
    private int _threads;

    /// <summary>One that nothing was started under yet.</summary>
    public WorkUnderWay() => _mark = new AsyncLocal<bool>(OnMarkChanged);

    /// <summary>
    /// Whether a thread works on any of it now, or anything in this process waits for a thread. Between two pieces of
    /// work no thread has it for an instant, so it rests only once this has said no for a while.
    /// </summary>
    public bool IsGoingOn => Volatile.Read(ref _threads) > 0 || ThreadPool.PendingWorkItemCount > 0;

    /// <summary>Makes this, and counts as its work all that it starts.</summary>
    public T Start<T>(Func<T> make)
    {
        _mark.Value = true;
        try
        {
            return make();
        }
        finally
        {
            _mark.Value = false;
        }
    }

    /// <summary>A thread takes up marked work, or puts it down.</summary>
    private void OnMarkChanged(AsyncLocalValueChangedArgs<bool> mark)
    {
        if (mark.PreviousValue == mark.CurrentValue) return;

        if (mark.CurrentValue) Interlocked.Increment(ref _threads);
        else Interlocked.Decrement(ref _threads);
    }
}
