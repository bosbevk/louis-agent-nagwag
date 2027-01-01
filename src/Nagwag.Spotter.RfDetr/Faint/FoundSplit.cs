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
    /// <summary>How sure the model has to be of an animal before a person inside its box is in doubt.</summary>
    private const double SureAnimal = 0.5;

    /// <summary>How much of a person's box has to lie inside the animal's. Somebody beside a dog has less.</summary>
    private const double InsideAnimal = 0.9;

    /// <summary>Shares of pixels don't come out exact, so a hair under still counts.</summary>
    private const double Hair = 1e-9;

    private readonly PieceJoiner _joiner = new(limits.Join);

    /// <summary>What stays still and has called already.</summary>
    private readonly StillSpots _still = new(limits.Still, clock);

    /// <summary>The boxes of one photo, and whether it holds something without a box that is worth a look.</summary>
    public (IReadOnlyList<SpottedBox> Boxes, bool CallsForALook) Split(IReadOnlyList<RawFind> finds)
    {
        IReadOnlyList<RawFind> sure = [.. finds.Where(IsBox)];
        var boxes = _joiner.Join(sure);
        var faint = ListFaint(finds, boxes);

        // Both are asked each time: the first never goes quiet, and the second notes what it is given.
        var hasLostSomebody = _joiner.HasLostACutPerson(sure, boxes);
        var hasNewFaintOne = _still.SeeNew(faint);
        return ([.. boxes.Select(find => WithDoubt(find.Box, finds))], hasLostSomebody || hasNewFaintOne);
    }

    /// <summary>
    /// Whether a person may be there who has no box, however long they stay where they are. It notes nothing.
    /// </summary>
    public bool HasFaintPerson(IReadOnlyList<RawFind> finds)
    {
        IReadOnlyList<RawFind> sure = [.. finds.Where(IsBox)];
        var boxes = _joiner.Join(sure);
        return _joiner.HasLostACutPerson(sure, boxes) ||
               ListFaint(finds, boxes).Any(box => box.Kind == SpottedKind.Person);
    }

    /// <summary>The finds too faint for a box, but those a box stands for already.</summary>
    private IEnumerable<SpottedBox> ListFaint(IReadOnlyList<RawFind> finds, IReadOnlyList<RawFind> boxes) => finds
        .Where(find => !IsBox(find) && find.Box.Score >= limits.FaintScore && !_joiner.IsTaken(find, boxes))
        .Select(find => find.Box);

    /// <summary>
    /// A person's box, marked when it lies inside that of an animal the model is fairly sure of. It is read from all
    /// that was found, since the joiner lets go of an animal in a person's place.
    /// </summary>
    private static SpottedBox WithDoubt(SpottedBox box, IReadOnlyList<RawFind> finds) =>
        box.Kind == SpottedKind.Person && finds.Any(find =>
            find.Box is { Kind: SpottedKind.Animal, Score: >= SureAnimal } &&
            PieceJoiner.ShareInside(box.Area, find.Box.Area) + Hair >= InsideAnimal)
            ? box with { MayBeAnimal = true }
            : box;

    /// <summary>Forgets what stayed still, for a view that is another one now.</summary>
    public void Forget() => _still.Forget();

    /// <summary>
    /// Whether a find is sure enough for a box. An animal also has to lead its row; a person doesn't, since the model
    /// scores each class on its own, and somebody it is this sure of may never go quiet as a still spot.
    /// </summary>
    private bool IsBox(RawFind find) =>
        find.Box.Score >= limits.BoxScore && (find.Box.Kind == SpottedKind.Person || find.LeadsItsRow);
}
