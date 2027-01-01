using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Reading.Story.Others;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Stills;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;

/// <summary>
/// Leaves out of a description the things whose kind nobody could name, so neither the person nor an AI hears of "a
/// white unknown". One that was known before, or that the finder has a kind for, goes by that.
/// </summary>
internal static class UnknownThings
{
    /// <summary>The description with a kind for every thing in it.</summary>
    /// <param name="story">What the model described.</param>
    /// <param name="listed">What was known before, by the numbers the model was given.</param>
    /// <param name="finds">What the finder found by now; none while it still looks, or with no finder.</param>
    public static StoryReading Settle(StoryReading story, IReadOnlyList<ListedOther> listed, StillFinds? finds) =>
        story with
        {
            Others = [.. story.Others.Select(other => FindKind(other, listed, finds)).OfType<StoryOther>()],
            Changed = UnknownSaid.IsIn(story.Changed) ? "" : story.Changed,
            Marks = story.Marks is { } marks
                ? marks with { Marks = [.. marks.Marks.Where(mark => !IsUnknown(mark))] }
                : null
        };

    /// <summary>A thing with a kind to call it by; none when nobody has one.</summary>
    private static StoryOther? FindKind(StoryOther other, IReadOnlyList<ListedOther> listed, StillFinds? finds)
    {
        var isUnknown = UnknownNames.IsOne(other.Name) ||
                        (other.Kind is OtherKind.Thing && string.IsNullOrWhiteSpace(other.Name));
        if (!isUnknown) return other with { Name = UnknownNames.LeaveOut(other.Name) };
        // That it is an animal is a kind, which its name adds nothing to.
        if (other.IsAnimal) return other with { Name = "" };

        var known = listed.FirstOrDefault(one => one.Number == other.Like)?.Name ?? "";
        if (known.Length > 0 && !UnknownNames.IsOne(known)) return other with { Name = known };
        return other.Kind is OtherKind.Vehicle && FindVehicle(other, finds) is { Length: > 0 } vehicle
            ? other with { Name = vehicle }
            : null;
    }

    /// <summary>What the finder calls the vehicle it is surest of there; none when it is sure of none.</summary>
    private static string? FindVehicle(StoryOther other, StillFinds? finds) =>
        (finds?.Answer as Spotted)?.Vehicles?
            .Where(box => box.Score >= PhotoFind.LeastVehicleScore && PhotoThirds.Reaches(box.Area, other.Spot))
            .MaxBy(box => box.Score) is { } found
            ? PhotoFind.Of(found).Kind
            : null;

    private static bool IsUnknown(PhotoMark mark) => mark.PersonAt is null && UnknownNames.IsOne(mark.Name);
}
