using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Spotter.RfDetr.Engines;
using Nagwag.Spotter.RfDetr.Faint;

namespace Nagwag.Spotter.RfDetr;

/// <summary>
/// The spotter with the model RF-DETR behind it, run on this computer. It sends nothing anywhere. One look runs at a
/// time, and an answer holds all that was asked for: a look that fails or is called off answers with nothing at all.
/// </summary>
/// <remarks>
/// Adapter: it gives the model, its numbers and its joining the one face every spotter has. The limits on time and on
/// looks that pile up are <c>BoundedSpotter</c>'s, round it.
/// </remarks>
public sealed class RfDetrSpotter : ISpotter, IAsyncDisposable
{
    /// <summary>The longest that letting go waits for the look that runs.</summary>
    private static readonly TimeSpan LongestLetGo = TimeSpan.FromSeconds(2);

    private readonly SemaphoreSlim _turn = new(1, 1);
    private readonly LookEngine _engine;
    private readonly FoundSplit _split;
    private readonly TimeProvider _clock;
    private bool _isLetGo;

    /// <summary>How many times we were told to forget.</summary>
    private int _toldToForget;

    /// <summary>How many of those times the still spots were cleared for.</summary>
    private int _forgotten;

    internal RfDetrSpotter(LookEngine engine, RfDetrLimits limits, TimeProvider clock)
    {
        _engine = engine;
        _split = new FoundSplit(limits, clock);
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        // Read before the turn: a photo from before the forgetting clears nothing, and the next one clears it too.
        var toldToForget = Volatile.Read(ref _toldToForget);
        await _turn.WaitAsync(cancellationToken);
        try
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _isLetGo), this);
            return Look(photo, toldToForget, cancellationToken);
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>
    /// Lets the model go once no look is on it. A look that hasn't ended in two seconds is waited for no longer, and
    /// the model is let go when it ends after all.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isLetGo, true))
            return;

        var freeing = FreeAsync();
        try
        {
            await freeing.WaitAsync(LongestLetGo, _clock);
        }
        catch (TimeoutException) when (!freeing.IsCompleted)
        {
            // Whoever lets us go must not hang with the look. The freeing goes on by itself, for as long as it takes.
        }
    }

    /// <inheritdoc />
    public void Forget() => Interlocked.Increment(ref _toldToForget);

    /// <summary>Lets the model go when the look on it has ended, however long that takes.</summary>
    private async Task FreeAsync()
    {
        await _turn.WaitAsync();
        try
        {
            _engine.Dispose();
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>Has the engine look at every place, and makes boxes of what all of them showed.</summary>
    private Spotted Look(PhotoToSpot photo, int toldToForget, CancellationToken cancellationToken)
    {
        var found = _engine.Look(_engine.Press(photo), cancellationToken);

        // Asked before anything is noted as seen, so a look nobody waits for doesn't use up a faint find's one call.
        cancellationToken.ThrowIfCancellationRequested();
        if (_forgotten != toldToForget)
            _split.Forget();
        _forgotten = toldToForget;

        var (boxes, callsForALook) = _split.Split(found.Finds);

        return new Spotted(
            photo.Number, photo.TakenAt, boxes, callsForALook || found.HasOneOutside, photo.Care, found.Looked)
        {
            // One outside the view has no kind we know, so it may be a person too.
            HasFaintPerson = found.HasOneOutside || _split.HasFaintPerson(found.Finds),
            Vehicles = found.Vehicles,
            Things = found.Things.Join(boxes)
        };
    }
}
