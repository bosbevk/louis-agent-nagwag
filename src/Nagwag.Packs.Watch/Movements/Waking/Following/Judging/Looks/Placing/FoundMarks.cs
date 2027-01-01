using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Marks.Telling;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;

/// <summary>
/// The marks of a photo whose model gives no places: the person finder's own boxes of that same photo.
/// </summary>
/// <param name="look">What the photo came to, with the people the finder has in it.</param>
/// <param name="finds">All that the finder found on it; none when it was too late.</param>
internal sealed class FoundMarks(WeighedLook look, StillFinds? finds)
{
    /// <summary>The least score of a vehicle that gets a box. Fainter ones only bear out a model's word.</summary>
    private const double LeastScore = 0.3;

    /// <summary>The most boxes on one photo, so a crowd still has one each.</summary>
    private const int MostBoxes = 20;

    /// <summary>How many people are sure. Whoever only may be there gets no box.</summary>
    private int Sure => look.Verdict is PersonVerdict.Person ? look.Sure : 0;

    /// <summary>The marks for the short form, whose people stand in the finder's boxes; none when nothing is.</summary>
    public PhotoMarks? MarkStory(StoryReading story)
    {
        List<PhotoMark> people =
        [
            .. from one in story.Persons.Select((person, at) => (Person: person, At: at))
               where one.Person is { IsInABox: true, Area: not null }
               select MarkOf(one.Person.Seen, one.Person.Area!, one.At)
        ];
        var left = ListPeople().Where(area => !people.Exists(mark => mark.Area == area));
        people.AddRange(left.Take(Math.Max(0, Sure - story.Persons.Count)).Select(MarkSomebody));
        return Gather(people, story.Others);
    }

    /// <summary>
    /// The same for the long form, which lists people from left to right and gives no place. Only as many boxes as
    /// people say whose is whose.
    /// </summary>
    public PhotoMarks? MarkLook(LookReading read)
    {
        List<ViewArea> boxes = [.. ListPeople().Take(Sure).OrderBy(area => area.Left + (area.Width / 2))];
        var isKnown = boxes.Count == read.Persons.Count && look.Found.Count == boxes.Count;
        return Gather(boxes.Select((area, at) => isKnown ? MarkOf(read.Persons[at], area, at) : MarkSomebody(area)),
            []);
    }

    /// <summary>Everybody the finder has who can't be an animal, the surest first.</summary>
    private IEnumerable<ViewArea> ListPeople() => look.Found.Where(one => !one.MayBeAnimal)
        .OrderByDescending(one => one.Score).Select(one => one.Area);

    private PhotoMarks? Gather(IEnumerable<PhotoMark> people, IReadOnlyList<StoryOther> others)
    {
        if (finds?.Answer is not Spotted spotted) return null;

        var vehicles = (spotted.Vehicles ?? []).Where(box => box.Score >= LeastScore);
        var things = spotted.Boxes.Concat(vehicles).Where(box => box.Kind is not SpottedKind.Person);
        List<PhotoMark> marks = [.. people];
        // Two pieces of the photo may show one thing, whole and cut off, and the larger box is the whole.
        foreach (var box in things.OrderByDescending(box => box.Area.Width * box.Area.Height))
        {
            var kind = KindOf(box.Kind);
            if (!marks.Exists(mark => mark.Kind == kind && Overlap.IsMostlyOver(mark.Area, box.Area)))
                marks.Add(new PhotoMark(box.Area, kind, NameOf(box, others), "", null));
        }

        return marks.Count == 0
            ? null
            : new PhotoMarks([.. marks.Take(MostBoxes)], Math.Max(0, marks.Count - MostBoxes))
            {
                AreFound = true
            };
    }

    /// <summary>The finder's name for it, or a plain word for the vehicle the model described there.</summary>
    private static string NameOf(SpottedBox box, IReadOnlyList<StoryOther> others)
    {
        if (box.TellShortName() is { Length: > 0 } name) return name;

        List<StoryOther> vehicles = [.. others.Where(other => other.Kind is OtherKind.Vehicle)];
        var described = box.Kind is SpottedKind.Vehicle
            ? vehicles.Find(other => vehicles.Count == 1 || FoundVehicles.ReachesInto(box.Area, other.Spot))
            : null;
        return ThingNames.NameOf(new PhotoMark(box.Area, KindOf(box.Kind), described?.Name ?? "", "", null));
    }

    private static PhotoMark MarkOf(DescribedPerson person, ViewArea area, int at) => new(area, person.Word switch
    {
        PersonWord.Man => MarkKind.Man,
        PersonWord.Woman => MarkKind.Woman,
        PersonWord.Child => MarkKind.Child,
        _ => MarkKind.Person
    }, "", "", at);

    /// <summary>Somebody whom no model described, or nobody can say which of those it is.</summary>
    private static PhotoMark MarkSomebody(ViewArea area) =>
        new(area, MarkKind.Person, MarkKind.Person.Wire(), "", null);

    private static MarkKind KindOf(SpottedKind kind) => kind switch
    {
        SpottedKind.Person => MarkKind.Person,
        SpottedKind.Animal => MarkKind.Animal,
        SpottedKind.Vehicle => MarkKind.Vehicle,
        _ => MarkKind.Thing
    };
}
