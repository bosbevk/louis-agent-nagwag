namespace Nagwag.Packs.Watch.Movements.Story;

/// <summary>
/// The room one turn leaves for the first word about its photo, which only ever adds: it never holds back what the AI
/// has to tell, comes never after it, and quiet ends it at once.
/// </summary>
internal sealed class FirstWord : IDisposable
{
    /// <summary>Held while the word is told, so the turn's own end never overtakes it half-way.</summary>
    private readonly Lock _gate = new();

    private readonly CancellationTokenSource _stop;
    private bool _isOver;

    /// <summary>One that ends when the person asks for quiet or the whole watch stops, if not before.</summary>
    public FirstWord(CancellationToken hushed, CancellationToken stop)
    {
        _stop = CancellationTokenSource.CreateLinkedTokenSource(hushed, stop);
        // Kept, since a source that was let go gives none, and whoever looks may still ask for it then.
        Stop = _stop.Token;
    }

    /// <summary>Cancelled once nobody waits for the word any more.</summary>
    public CancellationToken Stop { get; }

    /// <summary>Whether nobody waits for the word any more.</summary>
    public bool IsOver
    {
        get
        {
            lock (_gate) return _isOver || _stop.IsCancellationRequested;
        }
    }

    /// <summary>Tells the word, unless its time is over.</summary>
    public void Tell(Action tell)
    {
        lock (_gate)
        {
            if (!IsOver) tell();
        }
    }

    /// <summary>
    /// The AI's turn is over, and with it this. It waits for the word only where the turn has nothing to tell of its
    /// photo, since the first look may then be the only one that saw somebody.
    /// </summary>
    /// <param name="telling">What looks and tells the word.</param>
    /// <param name="hasNews">Whether the turn itself has something to tell of its photo.</param>
    public async Task EndAsync(Task telling, bool hasNews)
    {
        if (!hasNews && !IsOver) await telling.WaitAsync(Stop).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        Close();
        await _stop.CancelAsync().ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    /// <summary>
    /// Lets no word be told from here on, once one that is being told is done. So after it, whether one was told is
    /// settled.
    /// </summary>
    public void Close()
    {
        lock (_gate) _isOver = true;
    }

    /// <summary>Lets its stop go.</summary>
    public void Dispose() => _stop.Dispose();
}
