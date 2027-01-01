using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Marks.Telling;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Movements.Recording.Finds;

/// <summary>
/// The marks of a photo whose model gives no places: the person finder's own boxes of that same photo.
/// </summary>
/// <param name="people">Everybody the finder has on it.</param>
/// <param name="sure">How many people are sure. Whoever only may be there gets no box.</param>
/// <param name="boxes">
/// Every box the finder has on it, faint vehicles too; none when it was too late, and then nothing is marked.
/// </param>
internal sealed class FoundMarks(IReadOnlyList<SpottedBox> people, int sure, IReadOnlyList<SpottedBox>? boxes)
{
    /// <summary>The things beside those, such as a bag. They come last, so none takes the box of somebody.</summary>
    public IReadOnlyList<SpottedThing> Things { get; init; } = [];

    /// <summary>The least score of a vehicle that gets a box. Fainter ones only bear out a model's word.</summary>
    private const double LeastScore = 0.3;

    /// <summary>The most boxes on one photo, so a crowd still has one each.</summary>
    private const int MostBoxes = 20;

    /// <summary>
    /// The marks for the short form, whose people stand in the finder's boxes; none when nothing is. Whoever may be in
    /// another's box is only a person there, since no name is better than a wrong one.
    /// </summary>
    public PhotoMarks? MarkStory(StoryReading story)
    {
        List<PhotoMark> marks =
        [
            .. from one in story.Persons.Select((person, at) => (Person: person, At: at))
               where one.Person is { IsInABox: true, Area: not null }
               select one.Person.HasOwnBox
                   ? MarkOf(one.Person.Seen, one.Person.Area!, one.At)
                   : MarkSomebody(one.Person.Area!)
        ];
        var left = ListPeople().Where(area => !marks.Exists(mark => mark.Area == area));
        marks.AddRange(left.Take(Math.Max(0, sure - story.Persons.Count)).Select(MarkSomebody));
        return Gather(marks, story.Others);
    }

    /// <summary>
    /// The same for the long form, which says nobody's place. So only one person alone is known by what they wear.
    /// </summary>
    /// <param name="read">The form, with only the people who are sure.</param>
    /// <param name="described">How many people the model described in all.</param>
    public PhotoMarks? MarkLook(LookReading read, int described)
    {
        List<ViewArea> areas = [.. ListPeople().Take(sure)];
        var isAlone = (areas.Count, people.Count, read.Persons.Count, described) is (1, 1, 1, 1);
        return Gather(areas.Select(area => isAlone ? MarkOf(read.Persons[0], area, at: 0) : MarkSomebody(area)), []);
    }

    /// <summary>Everybody the finder has who can't be an animal, the surest first.</summary>
    private IEnumerable<ViewArea> ListPeople() => people.Where(one => !one.MayBeAnimal)
        .OrderByDescending(one => one.Score).Select(one => one.Area);

    private PhotoMarks? Gather(IEnumerable<PhotoMark> somebody, IReadOnlyList<StoryOther> others)
    {
        if (boxes is null) return null;

        var drawn = boxes.Where(box => box.Kind is not SpottedKind.Person &&
                                        (box.Kind is not SpottedKind.Vehicle || box.Score >= LeastScore));
        List<PhotoMark> marks = [.. somebody];
        // Two pieces of the photo may show one thing, whole and cut off, and the larger box is the whole.
        foreach (var box in drawn.OrderByDescending(box => box.Area.Width * box.Area.Height))
        {
            var kind = KindOf(box.Kind);
            if (!marks.Exists(mark => mark.Kind == kind && Overlap.IsMostlyOver(mark.Area, box.Area)))
                marks.Add(new PhotoMark(box.Area, kind, NameOf(box, others), "", null));
        }

        marks.AddRange(ListThings().Select(thing => new PhotoMark(
            thing.Area, MarkKind.Thing, thing.Kind.Wire(), "", null)));

        return marks.Count == 0
            ? null
            : new PhotoMarks([.. marks.Take(MostBoxes)], Math.Max(0, marks.Count - MostBoxes))
            {
                AreFound = true
            };
    }

    /// <summary>The surest thing at each place, since one bag may be found as a backpack and a handbag.</summary>
    private List<SpottedThing> ListThings()
    {
        List<SpottedThing> kept = [];
        foreach (var thing in Things.OrderByDescending(one => one.Score))
        {
            if (!kept.Exists(stays => Overlap.AreAlike(stays.Area, thing.Area))) kept.Add(thing);
        }

        return kept;
    }

    /// <summary>The finder's name for it, or a plain word for the vehicle the model described there.</summary>
    private static string NameOf(SpottedBox box, IReadOnlyList<StoryOther> others)
    {
        if (box.TellShortName() is { Length: > 0 } name) return name;

        List<StoryOther> vehicles = [.. others.Where(other => other.Kind is OtherKind.Vehicle)];
        var described = box.Kind is SpottedKind.Vehicle
            ? vehicles.Find(other => vehicles.Count == 1 || PhotoThirds.Reaches(box.Area, other.Spot))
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
