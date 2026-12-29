using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Pictures.Pressing;
using Nagwag.Spotter.RfDetr.Faint;
using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Running;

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

    /// <summary>The order the next piece is taken in, so three looks in a row cover the whole width once.</summary>
    private static readonly int[] PiecesInTurn = [1, 3, 5, 2, 4];

    private readonly SemaphoreSlim _turn = new(1, 1);
    private readonly LoadedModel _model;
    private readonly FoundSplit _split;
    private readonly RfDetrLimits _limits;
    private readonly TimeProvider _clock;
    private int _nextPiece;
    private bool _isLetGo;

    internal RfDetrSpotter(LoadedModel model, RfDetrLimits limits, TimeProvider clock)
    {
        _model = model;
        _split = new FoundSplit(limits.BoxScore, limits.FaintScore, new StillSpots(clock));
        _limits = limits;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken);
        try
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _isLetGo), this);
            return Look(photo, cancellationToken);
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>
    /// Lets the model go once no look is on it. A look that hasn't ended in two seconds keeps it, and nothing is freed.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isLetGo, true))
            return;

        using var patience = new CancellationTokenSource(LongestLetGo, _clock);
        try
        {
            await _turn.WaitAsync(patience.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        try
        {
            _model.Dispose();
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>Runs the model on each place asked for, and makes boxes of what all of them found.</summary>
    private Spotted Look(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        int[] places = photo.Care is SpotterCare.AllPieces ? EveryPlace : [0, PiecesInTurn[_nextPiece]];
        var squares = PicturePresser.Press(
            photo.Picture.Jpeg.ToArray(), photo.Picture.StripRows, LoadedModel.Side,
            [.. places.Select(place => LookPieces.All[place])]);

        var finds = new List<RawFind>();
        foreach (var (place, square) in places.Zip(squares))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (dets, labels) = _model.Run(InputNumbers.From(square));
            finds.AddRange(FoundNumbers.Read(dets, labels, LookPieces.All[place], place, _limits.FaintScore));
        }

        // Asked before anything is noted as seen, so a look nobody waits for doesn't use up a faint find's one call.
        cancellationToken.ThrowIfCancellationRequested();
        var (boxes, callsForALook) = _split.Split(finds);
        if (photo.Care is SpotterCare.NextPiece)
            _nextPiece = (_nextPiece + 1) % PiecesInTurn.Length;

        return new Spotted(photo.Number, photo.TakenAt, boxes, callsForALook, photo.Care);
    }
}
