using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Spotting.Recovery;

/// <summary>One spotter that is ours, with the limits on its looks, from its first look to its letting go.</summary>
internal sealed class SpotterInUse(ISpotter spotter, TimeSpan longest, TimeProvider clock)
{
    private readonly BoundedSpotter _bounded = new(spotter, longest, clock);

    /// <summary>Lets a spotter go, when it is one that holds something.</summary>
    public static async Task LetGoAsync(ISpotter spotter)
    {
        if (spotter is IAsyncDisposable held)
            await held.DisposeAsync();
    }

    /// <summary>Asks it to look, within its time.</summary>
    public Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken) =>
        _bounded.LookAsync(photo, cancellationToken);

    /// <summary>Tells it to forget what earlier photos showed.</summary>
    public void Forget() => _bounded.Forget();

    /// <summary>Lets it go now. A look that runs is asked to stop and waited for a short while.</summary>
    public async Task LetGoAsync()
    {
        await _bounded.DisposeAsync();
        await LetGoAsync(spotter);
    }

    /// <summary>Lets it go once the look on it has ended, however long that takes.</summary>
    public async Task LetGoOnceFreeAsync()
    {
        await _bounded.WaitForTheLookAsync();
        await LetGoAsync(spotter);
    }
}
