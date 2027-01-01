using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;

/// <summary>Gives the finder's marks of a photo as far as the verdict on it bears them out.</summary>
internal static class JudgedMarks
{
    /// <summary>
    /// The marks of a photo that no model has read yet: the finder's animals and vehicles. Whoever it has alone only
    /// may be there, so they get none.
    /// </summary>
    /// <param name="finds">What the finder found on it; none while it still looks.</param>
    public static LabelledMarks? OfThings(StillFinds? finds) =>
        finds?.Answer is Spotted spotted &&
        new FoundMarks([], sure: 0, [.. spotted.Boxes, .. spotted.Vehicles ?? []])
            .MarkStory(new StoryReading(null, false, [], [], "", "")) is { } marks
            ? LabelledMarks.Of(marks, [])
            : null;

    /// <summary>The marks of this photo.</summary>
    /// <param name="look">What the photo came to, with the people the finder has in it.</param>
    /// <param name="finds">All that the finder found on it; none when it was too late.</param>
    public static FoundMarks Of(WeighedLook look, StillFinds? finds)
    {
        var people = look.Found.Select(one =>
            new SpottedBox(SpottedKind.Person, one.Area, one.Score) { MayBeAnimal = one.MayBeAnimal });
        var spotted = finds?.Answer as Spotted;
        var boxes = spotted?.Boxes.Concat(spotted.Vehicles ?? []).ToList();
        return new FoundMarks([.. people], look.Verdict is PersonVerdict.Person ? look.Sure : 0, boxes)
        {
            Things = spotted?.ListLooseThings() ?? []
        };
    }
}
