namespace Nagwag.Packs.Watch.Spotting.Stills.Waiting;

/// <summary>
/// How many photos of one movement came in, and how many of them the person finder looked at. Whatever it hasn't looked
/// at counts as not looked at, whyever that is.
/// </summary>
internal sealed class FinderCount
{
    private readonly Lock _gate = new();
    private readonly TaskCompletionSource _done = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _came;
    private int _looked;
    private int _failures;
    private int _longestRow;
    private bool _isOver;

    /// <summary>How many came in.</summary>
    public int Came => Volatile.Read(ref _came);

    /// <summary>How many were looked at.</summary>
    public int Looked => Volatile.Read(ref _looked);

    /// <summary>How many were not, those that still wait counted in.</summary>
    public int NotLooked => Came - Looked;

    /// <summary>How many of those were tried in vain or couldn't be read again.</summary>
    public int Failures => Volatile.Read(ref _failures);

    /// <summary>The most photos that waited at once.</summary>
    public int LongestRow => Volatile.Read(ref _longestRow);

    /// <summary>Done once the movement is over and none of its photos waits any more.</summary>
    public Task Done => _done.Task;

    /// <summary>One more came, and so many wait now.</summary>
    public void NoteCame(int waiting)
    {
        lock (_gate) (_came, _longestRow) = (_came + 1, Math.Max(_longestRow, waiting));
    }

    /// <summary>One was looked at, or never will be.</summary>
    public void NoteEnd(bool wasLookedAt)
    {
        lock (_gate)
        {
            if (wasLookedAt) _looked++;
            else _failures++;
            TellWhenDone();
        }
    }

    /// <summary>No more of them come.</summary>
    public void End()
    {
        lock (_gate)
        {
            _isOver = true;
            TellWhenDone();
        }
    }

    private void TellWhenDone()
    {
        if (_isOver && _looked + _failures == _came) _done.TrySetResult();
    }
}
