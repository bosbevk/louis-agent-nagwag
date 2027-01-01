using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Things;

/// <summary>
/// The things of one look, read from the same outputs as the people and apart from them, so no thing ever takes the
/// place of somebody.
/// </summary>
/// <param name="limits">Which things are told of, and how sure the model has to be.</param>
/// <param name="join">When a box counts as cut, and when two are one.</param>
internal sealed class FoundThings(ThingLimits limits, JoinLimits join)
{
    private readonly List<RawThing> _found = [];

    /// <summary>Adds the things of one run's outputs, which <see cref="FoundNumbers"/> checked before.</summary>
    /// <param name="dets">The boxes.</param>
    /// <param name="labels">The scores.</param>
    /// <param name="place">The place the run looked at.</param>
    /// <param name="run">The number of that place.</param>
    public void Add(TensorValues dets, TensorValues labels, ViewArea place, int run)
    {
        if (limits.Kinds.Count == 0)
            return;

        for (var row = 0; row < FoundNumbers.Rows; row++)
        {
            var (kind, score) = FindBest(labels.Numbers.AsSpan(row * DetrClasses.Count, DetrClasses.Count));
            if (score < limits.Score || !limits.Kinds.Contains(kind))
                continue;

            var said = dets.Numbers.AsSpan(row * PlacedRow.Sides, PlacedRow.Sides);
            if (PlacedRow.Of(said, place, join.CutEdge) is { } placed)
                _found.Add(new RawThing(new SpottedThing(kind, placed.ToArea(), score), run, placed.IsCut));
        }
    }

    /// <summary>
    /// Each thing once, the surest first. What says something only near a person is left out where none of these boxes
    /// is round one.
    /// </summary>
    public IReadOnlyList<SpottedThing> Join(IReadOnlyList<SpottedBox> boxes)
    {
        List<RawThing> kept = [];
        // Whole ones go first, so a part cut off by a piece's side finds the whole there, however sure it is itself.
        foreach (var one in _found.OrderBy(one => one.IsCut).ThenByDescending(one => one.Thing.Score))
        {
            if (!kept.Exists(stays => IsOne(stays, one)))
                kept.Add(one);
        }

        return
        [
            .. kept.Select(one => one.Thing)
                .Where(thing => !thing.Kind.NeedsAPerson() ||
                    boxes.Any(box => box.Kind is SpottedKind.Person && thing.IsNear(box.Area)))
                .OrderByDescending(thing => thing.Score)
        ];
    }

    /// <summary>Whether this is a thing that stays already, seen twice or in part.</summary>
    private bool IsOne(RawThing stays, RawThing one)
    {
        // A bakkie may be a car and a truck in one photo, and it is one vehicle all the same.
        var isOneKind = stays.Thing.Kind == one.Thing.Kind ||
            (stays.Thing.Kind.IsVehicle() && one.Thing.Kind.IsVehicle());
        var isAPart = one.IsCut && stays.Run != one.Run &&
            PieceJoiner.ShareInside(one.Thing.Area, stays.Thing.Area) > join.CutCovered;
        return isOneKind &&
            (isAPart || PieceJoiner.ShareOfBoth(stays.Thing.Area, one.Thing.Area) >= join.SameAcrossRuns);
    }

    /// <summary>The thing that scores highest in a row, whether or not it is one that is told of.</summary>
    private static (ThingKind Kind, double Score) FindBest(ReadOnlySpan<float> scores)
    {
        var best = DetrClasses.AnyVehicle;
        for (var number = 0; number < scores.Length; number++)
        {
            if (DetrClasses.ThingOf(number) is not null && scores[number] > scores[best])
                best = number;
        }

        return (DetrClasses.ThingOf(best)!.Value, FoundNumbers.ScoreOf(scores[best]));
    }
}
