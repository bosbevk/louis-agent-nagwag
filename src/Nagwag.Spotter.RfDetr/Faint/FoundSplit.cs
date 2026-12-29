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


    /// <summary>The boxes of one photo, and whether it holds something faint that is new.</summary>
    public (IReadOnlyList<SpottedBox> Boxes, bool CallsForALook) Split(IReadOnlyList<RawFind> finds)
    {
        var boxes = _joiner.Join([.. finds.Where(IsBox)]);
        var faint = finds
            .Where(find => !IsBox(find) && find.Box.Score >= limits.FaintScore && !_joiner.IsTaken(find, boxes))
            .Select(find => find.Box);

        return ([.. boxes.Select(find => find.Box)], _still.SeeNew(faint));
    }

    /// <summary>Whether a find is sure enough for a box: the highest in its row, from the higher score up.</summary>
    private bool IsBox(RawFind find) => find.LeadsItsRow && find.Box.Score >= limits.BoxScore;
}
