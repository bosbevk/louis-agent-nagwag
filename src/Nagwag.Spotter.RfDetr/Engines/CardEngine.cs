using Nagwag.Packs.Watch.Spotting;
using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Spotter.RfDetr.Engines;

/// <summary>
/// The engine on the graphics card for as long as the card works. A photo it can't look at is handed back for the
/// processor, and the card is tried again beside the looks.
/// </summary>
/// <remarks>
/// Circuit Breaker: after one fault or hang no photo waits for the card, and only a whole new engine that looked at an
/// empty picture brings it back. Without it each photo would lose its time to a card that is gone.
/// </remarks>
/// <param name="make">Makes an engine on the card that has looked once.</param>
/// <param name="limits">How long the card gets, and when it is tried again.</param>
/// <param name="tell">Hears each change, with its cause where there is one.</param>
/// <param name="clock">The time.</param>
internal sealed class CardEngine(
    Func<CancellationToken, Task<LookEngine>> make, CardLimits limits, Action<CardNews, Exception?> tell,
    TimeProvider clock) : IDisposable
{
    private readonly Lock _gate = new();

    // Never disposed: it has no timer, and a making that hangs may still read it.
    private readonly CancellationTokenSource _stop = new();
    private LookEngine? _engine;
    private long _takenAt;
    private bool _isLetGo;

    /// <summary>
    /// Makes the first engine, and waits no longer for it than its time. Without one the processor looks, and this
    /// goes on trying.
    /// </summary>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var making = MakeAsync();
        var wait = (Task)making.WaitAsync(limits.LongestStart, clock, cancellationToken);
        await wait.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (making.IsCompletedSuccessfully)
        {
            Take(await making);
            return;
        }

        var isCalledOff = cancellationToken.IsCancellationRequested;
        if (!isCalledOff)
            Tell(CardNews.NotUsed, making.IsCompleted ? making.Exception?.InnerException : new TimeoutException());

        // Also for one that was called off, so what comes of its making is let go.
        _ = Task.Run(() => BringBackAsync(making, limits.FirstPause), CancellationToken.None);
        if (isCalledOff)
            throw new OperationCanceledException(cancellationToken);
    }

    /// <summary>What the card found on this photo, or nothing when the processor has to look at it.</summary>
    /// <exception cref="Nagwag.Pictures.Opening.PictureRefusedException">The photo can't be opened.</exception>
    public async Task<PhotoFinds?> TryLookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        if (FindEngine() is not { } engine)
            return null;

        // Outside the guarded part, since a photo that can't be opened is no fault of the card's.
        var squares = engine.Press(photo);
        // With its token, or a look that was called off would end as a fault of the card's.
        var look = Task.Run(() => engine.Look(squares, cancellationToken), cancellationToken);
        await ((Task)look.WaitAsync(limits.LongestLook, clock, CancellationToken.None))
            .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (look.IsCompletedSuccessfully)
            return await look;

        // A look that was called off says nothing of the card.
        if (look.IsCanceled)
            cancellationToken.ThrowIfCancellationRequested();

        LeaveBehind(engine, look, look.IsCompleted ? look.Exception?.InnerException : new TimeoutException());
        return null;
    }

    /// <summary>Lets the engine go and tries no more. Only when no look is on it.</summary>
    public void Dispose()
    {
        LookEngine? engine;
        lock (_gate)
        {
            _isLetGo = true;
            (engine, _engine) = (_engine, null);
        }

        _stop.Cancel();
        engine?.Dispose();
    }

    /// <summary>Starts making an engine, on the pool since most of it blocks.</summary>
    private Task<LookEngine> MakeAsync() => Task.Run(() => make(_stop.Token), CancellationToken.None);

    /// <summary>The engine there is now, if any.</summary>
    private LookEngine? FindEngine()
    {
        lock (_gate)
            return _engine;
    }

    /// <summary>Takes a new engine into use, or lets it go when nobody wants one any more.</summary>
    private void Take(LookEngine engine)
    {
        lock (_gate)
        {
            if (!_isLetGo)
                (_engine, _takenAt) = (engine, clock.GetTimestamp());
        }

        if (ReferenceEquals(FindEngine(), engine))
            Tell(CardNews.Used, null);
        else
            engine.Dispose();
    }

    /// <summary>Puts an engine that failed aside, and begins to look for another.</summary>
    private void LeaveBehind(LookEngine engine, Task look, Exception? why)
    {
        lock (_gate)
            _engine = null;
        Tell(CardNews.NotUsed, why);

        // One that hardly lasted is no sooner back than any later try, so the person isn't told every few seconds.
        var lasted = clock.GetElapsedTime(_takenAt) >= limits.LaterPause;
        _ = Task.Run(async () =>
        {
            // A run that hangs can't be ended. Until it ends nothing new is opened on the card.
            await look.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            LetGo(engine);
            await BringBackAsync(null, lasted ? limits.FirstPause : limits.LaterPause);
        });
    }

    /// <summary>
    /// Tries until there is an engine again or this is let go, one making at a time. Files that aren't ours stay so,
    /// and aren't tried again.
    /// </summary>
    private async Task BringBackAsync(Task<LookEngine>? making, TimeSpan pause)
    {
        while (true)
        {
            try
            {
                if (making is not null)
                {
                    Take(await making);
                    return;
                }

                await Task.Delay(pause, clock, _stop.Token);
                (making, pause) = (MakeAsync(), limits.LaterPause);
            }
            catch (Exception fault) when (fault is PinnedFileException || _stop.IsCancellationRequested)
            {
                return;
            }
            catch (Exception)
            {
                // That it still can't be used is no news.
                making = null;
            }
        }
    }

    /// <summary>Lets an engine go whose card may be gone, which may fail too and then changes nothing.</summary>
    private static void LetGo(LookEngine engine)
    {
        try
        {
            engine.Dispose();
        }
        catch (Exception)
        {
            // Nothing is left to free, and the processor looks already.
        }
    }

    /// <summary>Tells it, where a log that can't be written must not cost the photo its look.</summary>
    private void Tell(CardNews news, Exception? why)
    {
        try
        {
            tell(news, why);
        }
        catch (Exception)
        {
            // There is nobody else to tell, and the photo is looked at either way.
        }
    }
}
