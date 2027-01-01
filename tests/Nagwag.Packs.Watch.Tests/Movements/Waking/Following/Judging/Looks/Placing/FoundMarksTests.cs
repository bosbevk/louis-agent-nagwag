using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Verdicts;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Looks.Placing;

/// <summary>A model that gives no places has its photo marked with the boxes of the person finder.</summary>
public sealed class FoundMarksTests
{
    private const string AMan = "man shirt blue cap boots ?";

    private static readonly ViewArea Left = new(0.1, 0.3, 0.2, 0.6);
    private static readonly ViewArea Right = new(0.7, 0.3, 0.2, 0.6);

    /// <summary>Whoever stands in a finder's box is marked there, by their place in the list.</summary>
    [Test]
    public void SomebodyInABox_IsMarkedThere()
    {
        var man = Who(AMan) with { Area = Left, IsInABox = true };

        var mark = Mark(Story([man]), [Person(Left)]).Marks.Single();

        Assert.That((mark.Area, mark.Kind, mark.PersonAt), Is.EqualTo((Left, MarkKind.Man, (int?)0)));
    }

    /// <summary>Somebody sure whom the model didn't describe is a person without a name.</summary>
    [Test]
    public void SomebodySureWithNoDescription_IsAPerson()
    {
        var man = Who(AMan) with { Area = Left, IsInABox = true };

        var marks = Mark(Story([man]), [Person(Left), Person(Right)], sure: 2).Marks;

        Assert.That((marks[1].Area, marks[1].Name, marks[1].PersonAt), Is.EqualTo((Right, "person", (int?)null)));
    }

    /// <summary>Whoever only may be there gets no box, and nor does one who may be the animal they lie in.</summary>
    [TestCase(0, false)]
    [TestCase(1, true)]
    public void AMaybe_HasNoBox(int sure, bool mayBeAnimal) => Assert.That(
        Of([Person(Left) with { MayBeAnimal = mayBeAnimal }], sure).MarkStory(Story([])), Is.Null);

    /// <summary>Animals and vehicles are marked by their short names, those nobody described too.</summary>
    [Test]
    public void AnimalsAndVehicles_AreMarkedByAShortName()
    {
        SpottedBox[] boxes = [new SpottedBox(SpottedKind.Animal, Left, 0.8) { Animal = AnimalKind.Dog }];
        SpottedBox[] vehicles = [new(SpottedKind.Vehicle, Right, 0.3)];

        var marks = Mark(Story([]), boxes, vehicles: vehicles).Marks;

        Assert.That(marks.Select(mark => (mark.Kind, mark.Name, mark.Area)), Is.EqualTo(new[]
        {
            (MarkKind.Animal, "dog", Left), (MarkKind.Vehicle, "vehicle", Right)
        }));
    }

    /// <summary>The finder's own name for a box counts first, and then a plain word of the description.</summary>
    [TestCase("truck", "blue car", "truck")]
    [TestCase("", "blue car", "car")]
    [TestCase("", "ALL CLEAR", "vehicle")]
    public void AVehicle_HasTheNameThatIsKnown(string found, string described, string expected)
    {
        var car = What("vehicle blue large", described) with { Spot = StorySpot.Right };
        SpottedBox[] vehicles = [new SpottedBox(SpottedKind.Vehicle, Right, 0.8) { Name = found }];

        Assert.That(Mark(Story([], car), [], vehicles: vehicles).Marks.Single().Name, Is.EqualTo(expected));
    }

    /// <summary>A faint vehicle has no box, and one that two pieces of the photo show has the larger one.</summary>
    [Test]
    public void AVehicle_HasOneBox_AndAFaintOneNone()
    {
        var half = new ViewArea(0.7, 0.3, 0.1, 0.6);
        SpottedBox[] vehicles =
        [
            new(SpottedKind.Vehicle, half, 0.9), new(SpottedKind.Vehicle, Right, 0.5),
            new(SpottedKind.Vehicle, Left, 0.29)
        ];

        Assert.That(Mark(Story([]), [], vehicles: vehicles).Marks.Single().Area, Is.EqualTo(Right));
    }

    /// <summary>With nothing found, or a finder that never looked, there are no marks at all.</summary>
    [Test]
    public void NothingFound_LeavesThePhotoPlain()
    {
        var story = Story([Who(AMan)]);

        Assert.That(Of([], 1).MarkStory(story), Is.Null);
        Assert.That(new FoundMarks(Weigh([], 1), null).MarkStory(story), Is.Null);
    }

    /// <summary>
    /// The long form says no place, only who stands from left to right. As many boxes as people are theirs in that
    /// order, and with another number nobody can say whose is whose.
    /// </summary>
    [Test]
    public void TheLongForm_GoesFromLeftToRight()
    {
        var two = Look(Who(AMan).Seen, Who("woman dress black none boots ?").Seen);

        var known = Of([Person(Right), Person(Left)], 2).MarkLook(two)!.Marks;
        var unknown = Of([Person(Right), Person(Left)], 2).MarkLook(Look(Who(AMan).Seen))!.Marks;

        Assert.That(known.Select(mark => (mark.Area, mark.PersonAt)),
            Is.EqualTo(new[] { (Left, (int?)0), (Right, 1) }));
        Assert.That(unknown.Select(mark => mark.PersonAt), Is.EqualTo(new int?[] { null, null }));
    }

    private static PhotoMarks Mark(StoryReading story, SpottedBox[] boxes, int sure = 1,
        SpottedBox[]? vehicles = null) => Of(boxes, sure, vehicles).MarkStory(story)!;

    private static FoundMarks Of(SpottedBox[] boxes, int sure, SpottedBox[]? vehicles = null)
    {
        var spotted = new Spotted(1, DateTimeOffset.UnixEpoch, boxes, CallsForALook: false, SpotterCare.AllPieces, [])
        {
            Vehicles = vehicles
        };
        var finds = new StillFinds(spotted, Tracks: null);
        return new FoundMarks(Weigh(FoundPerson.ListIn(finds), sure), finds);
    }

    private static WeighedLook Weigh(IReadOnlyList<FoundPerson> found, int sure) => new(
        new EyePhoto(new byte[] { 1 }, "Taken."), sure > 0 ? PersonVerdict.Person : PersonVerdict.Maybe,
        ModelSaid.Person, sure, sure)
    { HasLooked = true, Found = found };

    private static SpottedBox Person(ViewArea area) => new(SpottedKind.Person, area, 0.9);

    private static StoryReading Story(StoryPerson[] persons, params StoryOther[] others) =>
        new(persons.Length, false, persons, others, "", "");

    private static LookReading Look(params DescribedPerson[] persons) =>
        new(new PictureReading([], [], PeopleSeen.CannotTell, false), persons);
}
