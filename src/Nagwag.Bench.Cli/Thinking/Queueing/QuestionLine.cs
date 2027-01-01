namespace Nagwag.Bench.Cli.Thinking.Queueing;

/// <summary>
/// The places one agent has at a model's server, and who waits for one. From its first question until it is done, a
/// movement's first look goes before all others, which keep the order they came in.
/// </summary>
/// <param name="places">How many questions may be answered at once.</param>
internal sealed class QuestionLine(int places = 1)
{
    private readonly Lock _gate = new();
    private readonly LinkedList<TaskCompletionSource> _first = [];
    private readonly LinkedList<TaskCompletionSource> _others = [];

    /// <summary>The first looks that go on. One may ask its next question only once it has its last answer.</summary>
    private readonly HashSet<Task> _looks = [];

    private int _taken;

    /// <summary>
    /// Waits for a place, which the caller then has until <see cref="Leave"/>. It is never taken from a question
    /// that is being answered.
    /// </summary>
    /// <param name="look">The first look that asks, done when that is; none for any other question.</param>
    /// <param name="stop">What ends the waiting. A place that came at that same moment goes on to the next.</param>
    public async Task EnterAsync(Task? look, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        var queue = look is null ? _others : _first;
        var turn = Join(queue, look, out var isNew);
        if (isNew) _ = ForgetAsync(look!);
        try
        {
            await turn.Task.WaitAsync(stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            if (!TryGiveUp(queue, turn)) Leave();
            throw;
        }
    }

    /// <summary>Gives the place to whoever is next.</summary>
    public void Leave()
    {
        lock (_gate)
        {
            _taken--;
            GiveToTheNext();
        }
    }

    /// <summary>Lets the others go on once this look is done.</summary>
    private async Task ForgetAsync(Task look)
    {
        await look.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        EndLook(look);
    }

    /// <summary>Takes a turn in this queue, which is given at once when the place is free.</summary>
    private TaskCompletionSource Join(LinkedList<TaskCompletionSource> queue, Task? look, out bool isNew)
    {
        var turn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            isNew = look is not null && _looks.Add(look);
            queue.AddLast(turn);
            GiveToTheNext();
        }

        return turn;
    }

    /// <summary>Whether it still waited, and does no longer; else it was given the place already.</summary>
    private bool TryGiveUp(LinkedList<TaskCompletionSource> queue, TaskCompletionSource turn)
    {
        lock (_gate) return queue.Remove(turn);
    }

    private void EndLook(Task look)
    {
        lock (_gate)
        {
            _looks.Remove(look);
            GiveToTheNext();
        }
    }

    /// <summary>Lets the next ones in while a place is free. It is called with the gate held.</summary>
    private void GiveToTheNext()
    {
        while (_taken < places)
        {
            var queue = _first.Count > 0 ? _first : _others;
            if (queue.First is not { } next || (_first.Count == 0 && _looks.Count > 0)) return;

            _taken++;
            queue.Remove(next);
            next.Value.SetResult();
        }
    }
}
