using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Pieces;

namespace Nagwag.Spotter.RfDetr.Faint;

/// <summary>
/// Where the two thresholds sit. From the higher one come boxes; from the lower one only a yes or no, whether something
/// is worth a closer look. A faint find's place, kind and score never leave here, so nobody can take it for a box.
/// </summary>
/// <param name="limits">The two thresholds, and the numbers for joining and for what stays still.</param>
/// <param name="clock">The time, for what stays still.</param>
internal sealed class FoundSplit(RfDetrLimits limits, TimeProvider clock)
{
    private readonly PieceJoiner _joiner = new(limits.Join);

    /// <summary>What stays still and has called already.</summary>
    private readonly StillSpots _still = new(limits.Still, clock);

    /// <summary>The boxes of one photo, and whether it holds something without a box that is worth a look.</summary>
    public (IReadOnlyList<SpottedBox> Boxes, bool CallsForALook) Split(IReadOnlyList<RawFind> finds)
    {
        IReadOnlyList<RawFind> sure = [.. finds.Where(IsBox)];
        var boxes = _joiner.Join(sure);
        var faint = finds
            .Where(find => !IsBox(find) && find.Box.Score >= limits.FaintScore && !_joiner.IsTaken(find, boxes))
            .Select(find => find.Box);

        // Both are asked each time: the first never goes quiet, and the second notes what it is given.
        var hasLostSomebody = _joiner.HasLostACutPerson(sure, boxes);
        var hasNewFaintOne = _still.SeeNew(faint);
        return ([.. boxes.Select(find => find.Box)], hasLostSomebody || hasNewFaintOne);
    }

    /// <summary>Forgets what stayed still, for a view that is another one now.</summary>
    public void Forget() => _still.Forget();

    /// <summary>
    /// Whether a find is sure enough for a box. An animal also has to lead its row; a person doesn't, since the model
    /// scores each class on its own, and somebody it is this sure of may never go quiet as a still spot.
    /// </summary>
    private bool IsBox(RawFind find) =>
        find.Box.Score >= limits.BoxScore && (find.Box.Kind == SpottedKind.Person || find.LeadsItsRow);
}
