using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Pieces;

namespace Nagwag.Spotter.RfDetr.Faint;

/// <summary>
/// Where the two thresholds sit. From the higher one come boxes; from the lower one only a yes or no, whether something
/// is worth a closer look. A faint find's place, kind and score never leave here, so nobody can take it for a box.
/// </summary>
/// <param name="boxScore">The score from which a find is a box.</param>
/// <param name="faintScore">The score from which a find calls for a look.</param>
/// <param name="still">What stays still and has called already.</param>
internal sealed class FoundSplit(double boxScore, double faintScore, StillSpots still)
{
    /// <summary>The boxes of one photo, and whether it holds something faint that is new.</summary>
    public (IReadOnlyList<SpottedBox> Boxes, bool CallsForALook) Split(IReadOnlyList<RawFind> finds)
    {
        var boxes = PieceJoiner.Join([.. finds.Where(IsBox)]);
        var faint = finds
            .Where(find => !IsBox(find) && find.Box.Score >= faintScore && !PieceJoiner.IsTaken(find, boxes))
            .Select(find => find.Box);

        return ([.. boxes.Select(find => find.Box)], still.SeeNew(faint));
    }

    /// <summary>Whether a find is sure enough for a box: the highest in its row, from the higher score up.</summary>
    private bool IsBox(RawFind find) => find.LeadsItsRow && find.Box.Score >= boxScore;
}
