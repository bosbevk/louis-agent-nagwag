using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Spotting.Sharing;

/// <summary>
/// One spotter for the watch and for the person's own questions. Whoever comes second waits for the first, where the
/// spotter itself would turn them away as busy.
/// </summary>
/// <param name="inner">What looks. Whoever made it lets it go.</param>
internal sealed class SharedSpotter(ISpotter inner) : ISpotter
{
    private readonly SemaphoreSlim _turn = new(1, 1);

    /// <summary>The fitted spotter, with everybody taking turns; none stays none.</summary>
    public static FittedSpotter? Of(FittedSpotter? fitted) =>
        fitted is null ? null : fitted with { Spotter = new SharedSpotter(fitted.Spotter) };

    /// <inheritdoc />
    public async Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken);
        try
        {
            return await inner.LookAsync(photo, cancellationToken);
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <inheritdoc />
    public void Forget() => inner.Forget();
}
