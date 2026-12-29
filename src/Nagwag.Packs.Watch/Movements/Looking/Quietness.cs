namespace Nagwag.Packs.Watch.Movements.Looking;

/// <summary>Whether quiet is asked for, how often that changed, and what is broken off when it begins.</summary>
internal sealed class Quietness
{
    /// <summary>How often it was asked for or lifted. Odd while it is quiet.</summary>
    private int _changes;

    private CancellationTokenSource _hushed = new();

    /// <summary>How often it changed, so that whoever runs a while can tell whether it did meanwhile.</summary>
    public int Changes => Volatile.Read(ref _changes);

    /// <summary>Whether it is quiet now.</summary>
    public bool IsNow => Changes % 2 != 0;

    /// <summary>Cancelled when quiet is next asked for.</summary>
    public CancellationToken Hushed => Volatile.Read(ref _hushed).Token;

    /// <summary>Asks for quiet or lifts it.</summary>
    public void Set(bool quiet)
    {
        var changes = Changes;
        if (changes % 2 != 0 != quiet) Interlocked.CompareExchange(ref _changes, changes + 1, changes);
        // Not awaited, so the person's typing never waits for what a turn does when it ends.
        if (quiet) _ = Interlocked.Exchange(ref _hushed, new()).CancelAsync();
    }
}
