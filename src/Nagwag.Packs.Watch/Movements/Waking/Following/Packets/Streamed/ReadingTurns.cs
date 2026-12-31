namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets.Streamed;

/// <summary>
/// Lets one movement at a time have its packets read. While one is read only the newest of the others waits, so a slow
/// model never falls further and further behind.
/// </summary>
internal sealed class ReadingTurns
{
    private readonly SemaphoreSlim _turn = new(1, 1);

    /// <summary>Lets go of whoever came last, once somebody newer comes.</summary>
    private CancellationTokenSource? _newest;

    /// <summary>Waits for a turn, which <see cref="End"/> gives back. False when a newer one waits instead.</summary>
    public async Task<bool> BeginAsync(CancellationToken stop)
    {
        // It has no timer and hangs on nothing, so nobody has to let go of it.
        var letGo = new CancellationTokenSource();
        if (Interlocked.Exchange(ref _newest, letGo) is { } before) await before.CancelAsync().ConfigureAwait(false);

        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop, letGo.Token);
        try
        {
            await _turn.WaitAsync(either.Token).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested)
        {
            return false;
        }
    }

    /// <summary>The turn is over.</summary>
    public void End() => _turn.Release();
}
