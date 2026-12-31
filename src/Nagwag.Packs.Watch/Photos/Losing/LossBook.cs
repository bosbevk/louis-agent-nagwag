namespace Nagwag.Packs.Watch.Photos.Losing;

/// <summary>
/// Counts the watch's photos and those of them that were lost, for the whole chat, and gathers what was lost until the
/// event is over, so each reason is told once.
/// </summary>
/// <param name="clock">The steady time.</param>
internal sealed class LossBook(TimeProvider clock)
{
    /// <summary>
    /// How long after the last loss it is told where nothing says that the event is over, as with single photos.
    /// </summary>
    public static TimeSpan GatherFor { get; } = TimeSpan.FromSeconds(30);

    private readonly Lock _gate = new();

    /// <summary>What isn't told yet, by its reason and whether it has a number.</summary>
    private readonly SortedDictionary<(LossCause, bool), PhotoLoss> _untold = [];

    private PhotoCount _count = new(0, 0, null, false);
    private int _takings;
    private ITimer? _gathering;

    /// <summary>Gets what was lost once the event is over, each reason once. It must be quick.</summary>
    public Action<IReadOnlyList<PhotoLoss>>? WhenOver { get; set; }

    /// <summary>Whether it isn't the time to tell anybody, so what was lost waits.</summary>
    public Func<bool> MustWait { get; init; } = () => false;

    /// <summary>The count so far.</summary>
    public PhotoCount Count => Volatile.Read(ref _count);

    /// <summary>The Eye took so many photos for the watch, whatever becomes of them.</summary>
    public void NoteTaken(long photos)
    {
        lock (_gate) Volatile.Write(ref _count, _count with { Taken = _count.Taken + photos });
    }

    /// <summary>These were lost, which <see cref="NoteTaken"/> has counted too.</summary>
    public void NoteLost(PhotoLoss loss)
    {
        lock (_gate)
        {
            Volatile.Write(ref _count, _count with
            {
                Lost = _count.Lost + loss.Photos,
                LastCause = loss.Cause,
                MayMissMore = _count.MayMissMore || loss.Photos == 0
            });
            var key = (loss.Cause, loss.Photos == 0);
            _untold[key] = _untold.TryGetValue(key, out var before) ? before.Join(loss) : loss;
            if (_takings == 0) GatherOn();
        }
    }

    /// <summary>Photos come one after the other from now on, so what is lost is told once they are over.</summary>
    public void BeginTaking()
    {
        lock (_gate) _takings++;
    }

    /// <summary>They are over, and what was lost is told.</summary>
    public void EndTaking()
    {
        lock (_gate) _takings--;
        TellNow();
    }

    /// <summary>Tells what was lost, unless photos still come or nobody may be told now.</summary>
    public void TellNow()
    {
        if (TakeUntold() is { Count: > 0 } losses) WhenOver?.Invoke(losses);
    }

    /// <summary>What is to be told now, which is then no longer here.</summary>
    private IReadOnlyList<PhotoLoss> TakeUntold()
    {
        lock (_gate)
        {
            if (_takings > 0 || _untold.Count == 0) return [];

            if (MustWait())
            {
                GatherOn();
                return [];
            }

            _gathering?.Dispose();
            _gathering = null;
            PhotoLoss[] losses = [.. _untold.Values];
            _untold.Clear();
            return losses;
        }
    }

    /// <summary>Tells a while from now, counted anew. The gate is held.</summary>
    private void GatherOn()
    {
        _gathering ??= clock.CreateTimer(_ => TellNow(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _gathering.Change(GatherFor, Timeout.InfiniteTimeSpan);
    }
}
