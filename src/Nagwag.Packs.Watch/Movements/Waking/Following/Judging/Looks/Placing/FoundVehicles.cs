using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;

/// <summary>
/// Holds what a model calls a vehicle against what the person finder found, since a model takes a gate for one.
/// </summary>
/// <param name="listed">The vehicles that were known before, by the numbers the model was given.</param>
internal sealed class FoundVehicles(IReadOnlyList<ListedOther> listed)
{
    /// <summary>The least score of a vehicle that may be told as one that came. A gate may be a faint one.</summary>
    private const double SureScore = 0.5;

    /// <summary>Whether the looks before this one found no vehicle, and none that came since was described.</summary>
    public bool FoundNoneBefore { get; init; }

    /// <summary>The description without the vehicles the finder looked for in vain.</summary>
    /// <param name="story">What the model described.</param>
    /// <param name="finds">What the finder found by now; none while it still looks.</param>
    public StoryReading BearOut(StoryReading story, StillFinds? finds)
    {
        if (finds is { Answer: Spotted { Vehicles: null } }) return story;

        var found = (finds?.Answer as Spotted)?.Vehicles;
        var said = story.Others.Count(IsVehicle);
        // A car of before that the finder misses in one photo is still that car.
        List<StoryOther> wrong = found is null
            ? []
            : [.. story.Others.Where(other => IsVehicle(other) && !IsKnown(other) && !IsFound(other, found, said))];
        return story with
        {
            Others = [.. story.Others.Where(other => !wrong.Contains(other)).Select(Prove)],
            Marks = story.Marks is { } marks
                ? marks with { Marks = [.. marks.Marks.Where(mark => !wrong.Exists(other => IsMarkOf(mark, other)))] }
                : null
        };

        StoryOther Prove(StoryOther other) => IsVehicle(other)
            ? other with
            {
                Proof = found is not null && IsFound(other, found, said) ? VehicleProof.Found : VehicleProof.NotLooked,
                HasCome = FoundNoneBefore && found is not null &&
                          IsFound(other, [.. found.Where(box => box.Score >= SureScore)], said)
            }
            : other;
    }

    private static bool IsVehicle(StoryOther other) => other.Kind is OtherKind.Vehicle;

    private bool IsKnown(StoryOther other) =>
        listed.Any(before => before.Kind is OtherKind.Vehicle && before.Number == other.Like);

    /// <summary>
    /// Whether the finder has a vehicle there. A model is often wrong about the place, so for its only vehicle any one
    /// will do.
    /// </summary>
    private static bool IsFound(StoryOther other, IReadOnlyList<SpottedBox> found, int said) =>
        found.Any(box => said == 1 || PhotoThirds.Reaches(box.Area, other.Spot));

    private static bool IsMarkOf(PhotoMark mark, StoryOther other) =>
        mark.Kind is MarkKind.Vehicle && mark.Area == other.Area;
}
