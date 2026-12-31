namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets.Streamed;

/// <summary>
/// Lets no more packets be read at once than the model may. The next turn goes to the newest movement that waits for
/// one, so what is left of an older one never holds it up.
/// </summary>
/// <param name="atOnce">How many turns there are.</param>
internal sealed class ReadingTurns(int atOnce)
{
    private readonly Lock _gate = new();

    /// <summary>Who waits, by the number of the movement.</summary>
    private readonly PriorityQueue<TaskCompletionSource, int> _waiting = new();

    /// <summary>How many turns nobody has.</summary>
    private int _free = atOnce;

    /// <summary>Waits for a turn, which <see cref="End"/> gives back.</summary>
    /// <param name="movement">Which movement it is for, a newer one with a higher number.</param>
    /// <param name="stop">Ends the wait.</param>
    public async Task BeginAsync(int movement, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        if (LineUp(movement) is not { } turn) return;

        // Whichever of the turn and the stop comes first counts, so no turn is given to somebody who left.
        await using var leaving = stop.Register(() => turn.TrySetCanceled(stop));
        await turn.Task.ConfigureAwait(false);
    }

    /// <summary>The turn is over, and the next in line has it.</summary>
    public void End()
    {
        lock (_gate)
        {
            while (_waiting.TryDequeue(out var next, out _))
                if (next.TrySetResult()) return;

            _free++;
        }
    }

    /// <summary>A place in the line; none when a turn was free, which is then taken.</summary>
    private TaskCompletionSource? LineUp(int movement)
    {
        lock (_gate)
        {
            if (_free > 0)
            {
                _free--;
                return null;
            }

            var turn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // The queue gives the lowest first.
            _waiting.Enqueue(turn, -movement);
            return turn;
        }
    }
}
