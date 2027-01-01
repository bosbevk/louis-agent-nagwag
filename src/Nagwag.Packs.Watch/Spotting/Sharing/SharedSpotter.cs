using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Spotting.Sharing;

/// <summary>
/// One spotter for the watch and for the person's own questions. Whoever comes second waits for the first, where the
/// spotter itself would turn them away as busy. A look nobody waits for gives way to one that somebody does.
/// </summary>
/// <param name="inner">What looks. Whoever made it lets it go.</param>
internal sealed class SharedSpotter(ISpotter inner) : ISpotter
{
    private readonly SemaphoreSlim _turn = new(1, 1);

    /// <summary>What has the look that runs give way; none while it is one that somebody waits for.</summary>
    private volatile CancellationTokenSource? _way;

    /// <summary>How many looks that somebody waits for wait here.</summary>
    private int _waiting;

    /// <summary>The fitted spotter, with everybody taking turns; none stays none.</summary>
    public static FittedSpotter? Of(FittedSpotter? fitted) =>
        fitted is null ? null : fitted with { Spotter = new SharedSpotter(fitted.Spotter) };

    /// <inheritdoc />
    public async Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        await WaitForTurnAsync(isWaitedFor: photo.GivesWay is null, cancellationToken);
        try
        {
            photo.Begins?.Invoke();
            return await inner.LookAsync(photo.GivesWay is { } way ? GivingWay(photo, way) : photo, cancellationToken);
        }
        finally
        {
            _way = null;
            _turn.Release();
        }
    }

    private async Task WaitForTurnAsync(bool isWaitedFor, CancellationToken stop)
    {
        if (isWaitedFor)
        {
            Interlocked.Increment(ref _waiting);
            _ = _way?.CancelAsync();
        }

        try
        {
            await _turn.WaitAsync(stop);
        }
        finally
        {
            if (isWaitedFor) Interlocked.Decrement(ref _waiting);
        }
    }

    /// <summary>The same photo, whose look gives way to whoever waits here too.</summary>
    private PhotoToSpot GivingWay(PhotoToSpot photo, CancellationToken way)
    {
        // Never disposed, since somebody may still tell it to give way when its look is over.
        var either = CancellationTokenSource.CreateLinkedTokenSource(way);
        _way = either;
        // Whoever came just before that couldn't tell it.
        if (Volatile.Read(ref _waiting) > 0) _ = either.CancelAsync();
        return photo with { GivesWay = either.Token };
    }

    /// <inheritdoc />
    public void Forget() => inner.Forget();
}
