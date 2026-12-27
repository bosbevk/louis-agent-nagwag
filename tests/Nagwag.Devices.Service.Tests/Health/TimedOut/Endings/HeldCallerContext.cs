using System.Collections.Concurrent;

namespace Nagwag.Devices.Service.Tests.Health.TimedOut.Endings;

/// <summary>
/// A caller's thread that is busy: what is sent back to it waits in a queue until the test lets it run, so the test can
/// act after a call has ended and before its caller has heard.
/// </summary>
internal sealed class HeldCallerContext : SynchronizationContext
{
    private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> _queued = new();
    private readonly TaskCompletionSource _sentBack = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Done once something was sent back to this thread.</summary>
    public Task SentBack => _sentBack.Task;

    /// <summary>Makes this call on that thread, and puts the thread's own context back.</summary>
    public T Call<T>(Func<T> call)
    {
        var before = Current;
        SetSynchronizationContext(this);
        try
        {
            return call();
        }
        finally
        {
            SetSynchronizationContext(before);
        }
    }

    /// <inheritdoc />
    public override void Post(SendOrPostCallback d, object? state)
    {
        _queued.Enqueue((d, state));
        _sentBack.TrySetResult();
    }

    /// <summary>Runs, on the test's thread, all that was sent back.</summary>
    public void RunQueued()
    {
        while (_queued.TryDequeue(out var sent))
            sent.Callback(sent.State);
    }
}
