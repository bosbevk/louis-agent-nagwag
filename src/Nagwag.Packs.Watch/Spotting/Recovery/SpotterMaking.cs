namespace Nagwag.Packs.Watch.Spotting.Recovery;

/// <summary>One try at making a new spotter, which runs beside the looks and may be given up on.</summary>
internal sealed class SpotterMaking
{
    // Never disposed: it has no timer and no link, and may be used after the making has ended.
    private readonly CancellationTokenSource _stop = new();
    private readonly TimeProvider _clock;
    private readonly long _started;

    /// <summary>Starts making one.</summary>
    public SpotterMaking(Func<CancellationToken, Task<ISpotter>> make, TimeProvider clock)
    {
        _clock = clock;
        _started = clock.GetTimestamp();

        // On the pool, since loading a model can hold its thread for seconds.
        Made = Task.Run(() => make(_stop.Token));
    }

    /// <summary>Ends with the spotter, or with why there is none.</summary>
    public Task<ISpotter> Made { get; }

    /// <summary>Whether it has run for this long.</summary>
    public bool HasTaken(TimeSpan time) => _clock.GetElapsedTime(_started) >= time;

    /// <summary>
    /// Asks it to stop, and lets go what it still brings. It ends when the making has really ended.
    /// </summary>
    public async Task GiveUpAsync()
    {
        await _stop.CancelAsync();
        await ((Task)Made).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (Made.IsCompletedSuccessfully)
            await SpotterInUse.LetGoAsync(await Made);
    }
}
