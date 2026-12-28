namespace Nagwag.Bench.Cli.Typing;

/// <summary>
/// Whether the chat waits for a new line now: no answer runs, and none of its questions is open. Whoever starts
/// something by itself waits for that here.
/// </summary>
internal sealed class ChatPause
{
    private readonly Lock _gate = new();
    private TaskCompletionSource _free = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The chat waits for a line at its prompt.</summary>
    public void Begin()
    {
        lock (_gate) _free.TrySetResult();
    }

    /// <summary>A line came, which may bring an answer.</summary>
    public void End()
    {
        lock (_gate)
        {
            if (_free.Task.IsCompleted)
                _free = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    /// <summary>Waits until the chat waits for a line, for at most this long, and gives whether it does.</summary>
    public async Task<bool> WaitAsync(TimeSpan longest, TimeProvider clock, CancellationToken cancellationToken)
    {
        try
        {
            await FindNextRoom().WaitAsync(longest, clock, cancellationToken);
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    /// <summary>Is done while there is room, or as soon as there is some.</summary>
    private Task FindNextRoom()
    {
        lock (_gate) return _free.Task;
    }
}
