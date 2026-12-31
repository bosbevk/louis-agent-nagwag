namespace Nagwag.Packs.Watch.Movements.Looking;

/// <summary>Whether quiet is asked for, how often that changed, and what is broken off when it begins.</summary>
internal sealed class Quietness
{
    private readonly Lock _gate = new();

    /// <summary>How often it was asked for or lifted. Odd while it is quiet.</summary>
    private int _changes;

    private CancellationTokenSource _hushed = new();

    /// <summary>How often it changed, so that whoever runs a while can tell whether it did meanwhile.</summary>
    public int Changes => Volatile.Read(ref _changes);

    /// <summary>Whether it is quiet now.</summary>
    public bool IsNow => Changes % 2 != 0;

    /// <summary>Cancelled when quiet is next asked for.</summary>
    public CancellationToken Hushed => Volatile.Read(ref _hushed).Token;

    /// <summary>
    /// Asks for quiet or lifts it. What was broken off hears of it a moment later, so what must never happen in quiet
    /// goes through <see cref="TryDo"/>.
    /// </summary>
    public void Set(bool quiet)
    {
        lock (_gate)
        {
            if (IsNow != quiet) Volatile.Write(ref _changes, _changes + 1);
            // Not awaited, so the person's typing never waits for what a turn does when it ends.
            if (quiet) _ = Interlocked.Exchange(ref _hushed, new()).CancelAsync();
        }
    }

    /// <summary>
    /// Does this, unless it is quiet or was since <see cref="Changes"/> was this. It is done whole before quiet begins,
    /// or not at all, so it has to be short.
    /// </summary>
    public bool TryDo(int since, Action what)
    {
        lock (_gate)
        {
            if (IsNow || _changes != since) return false;

            what();
            return true;
        }
    }
}
