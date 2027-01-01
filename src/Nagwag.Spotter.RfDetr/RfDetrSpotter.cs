using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Pictures.Pressing;
using Nagwag.Spotter.RfDetr.Faint;
using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Running;
using Nagwag.Spotter.RfDetr.Things;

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

    private static readonly int[] EveryPlace = [.. Enumerable.Range(0, LookPieces.All.Count)];

    private readonly SemaphoreSlim _turn = new(1, 1);
    private readonly LoadedModel _model;
    private readonly FoundSplit _split;
    private readonly RfDetrLimits _limits;
    private readonly TimeProvider _clock;
    private bool _isLetGo;

    /// <summary>How many times we were told to forget.</summary>
    private int _toldToForget;

    /// <summary>How many of those times the still spots were cleared for.</summary>
    private int _forgotten;

    internal RfDetrSpotter(LoadedModel model, RfDetrLimits limits, TimeProvider clock)
    {
        _model = model;
        _split = new FoundSplit(limits, clock);
        _limits = limits;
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
            _model.Dispose();
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>Runs the model on every place, and makes boxes of what all of them found.</summary>
    private Spotted Look(PhotoToSpot photo, int toldToForget, CancellationToken cancellationToken)
    {
        var squares = PicturePresser.Press(
            photo.Picture.Jpeg.ToArray(), photo.Picture.StripRows, LoadedModel.Side,
            LookPieces.All);

        var finds = new List<RawFind>();
        var vehicles = new List<SpottedBox>();
        var things = new FoundThings(_limits.Things, _limits.Join);
        var hasOneOutside = false;
        foreach (var (place, square) in EveryPlace.Zip(squares))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (dets, labels) = _model.Run(InputNumbers.From(square));
            var found = FoundNumbers.Read(
                dets, labels, LookPieces.All[place], place, _limits.FaintScore, _limits.Join.CutEdge);
            finds.AddRange(found.Finds);
            // One that two places show stands here twice, which changes nothing of whether a vehicle is there.
            vehicles.AddRange(found.Vehicles);
            hasOneOutside |= found.HasOneOutside;
            things.Add(dets, labels, LookPieces.All[place], place);
        }

        // Asked before anything is noted as seen, so a look nobody waits for doesn't use up a faint find's one call.
        cancellationToken.ThrowIfCancellationRequested();
        if (_forgotten != toldToForget)
            _split.Forget();
        _forgotten = toldToForget;

        var (boxes, callsForALook) = _split.Split(finds);

        return new Spotted(
            photo.Number, photo.TakenAt, boxes, callsForALook || hasOneOutside, photo.Care,
            [.. EveryPlace.Select(LookPieces.LookedAt)])
        {
            // One outside the view has no kind we know, so it may be a person too.
            HasFaintPerson = hasOneOutside || _split.HasFaintPerson(finds),
            Vehicles = vehicles,
            Things = things.Join(boxes)
        };
    }
}
