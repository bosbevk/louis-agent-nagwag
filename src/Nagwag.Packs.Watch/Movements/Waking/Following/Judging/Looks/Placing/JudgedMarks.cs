using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;

/// <summary>Gives the finder's marks of a photo as far as the verdict on it bears them out.</summary>
internal static class JudgedMarks
{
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
