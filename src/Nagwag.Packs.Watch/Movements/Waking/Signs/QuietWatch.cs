namespace Nagwag.Packs.Watch.Movements.Waking.Signs;

/// <summary>
/// Knows when it may be said that it is quiet again: somebody was there, they were told of as gone, and nobody came
/// back for a while. Whoever holds it lets only one thread in.
/// </summary>
/// <param name="after">How long nobody has to stay away.</param>
/// <param name="clock">The time.</param>
/// <param name="wake">Is called when that long has passed, on any thread.</param>
internal sealed class QuietWatch(TimeSpan after, TimeProvider clock, Action wake)
{
    /// <summary>Whether somebody was there since it was last said.</summary>
    private bool _isOwed;

    /// <summary>When the last of them had gone for sure; none while that isn't so.</summary>
    private long? _goneAt;

    private ITimer? _wait;

    /// <summary>Whether they stayed away that long.</summary>
    public bool IsDue => _goneAt is { } gone && clock.GetElapsedTime(gone) >= after;

    /// <summary>Takes in what a look came to.</summary>
    /// <param name="holdsSomebody">Whether somebody sure is there, or went and the person has yet to hear so.</param>
    /// <param name="canTell">Whether it clearly shows who is there, and nobody else may be.</param>
    public void Take(bool holdsSomebody, bool canTell)
    {
        _isOwed |= holdsSomebody;
        if (holdsSomebody || !canTell) Stop();
        else if (_isOwed && _goneAt is null)
        {
            _goneAt = clock.GetTimestamp();
            _wait = clock.CreateTimer(_ => wake(), null, after, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>It was said, or nobody wants to hear it.</summary>
    public void End()
    {
        Stop();
        _isOwed = false;
    }

    private void Stop()
    {
        _wait?.Dispose();
        (_wait, _goneAt) = (null, null);
    }
}
