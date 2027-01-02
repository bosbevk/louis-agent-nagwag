using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting.Boxes;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Recording.Finds;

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
        var man = Who(AMan) with { Area = Left, IsInABox = true, HasOwnBox = true };

        var mark = Mark(Story([man]), [Person(Left)]).Marks.Single();

        Assert.That((mark.Area, mark.Kind, mark.PersonAt), Is.EqualTo((Left, MarkKind.Man, (int?)0)));
    }

    /// <summary>Somebody sure whom the model didn't describe is a person without a name.</summary>
    [Test]
    public void SomebodySureWithNoDescription_IsAPerson()
    {
        var man = Who(AMan) with { Area = Left, IsInABox = true, HasOwnBox = true };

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

    /// <summary>One car found whole and in pieces has one box, and a faint find has none.</summary>
    [Test]
    public void OneCarFoundManyTimes_HasOneBox()
    {
        var (whole, beside) = (new ViewArea(0.24, 0.25, 0.57, 0.49), new ViewArea(0, 0.18, 0.25, 0.4));
        SpottedBox[] vehicles =
        [
            new(SpottedKind.Vehicle, new ViewArea(0.33, 0.25, 0.33, 0.48), 0.97),
            new(SpottedKind.Vehicle, whole, 0.96),
            new(SpottedKind.Vehicle, new ViewArea(0.34, 0.24, 0.26, 0.16), 0.86),
            new(SpottedKind.Vehicle, beside, 0.8),
            new(SpottedKind.Vehicle, new ViewArea(0.91, 0.25, 0.09, 0.07), 0.15)
        ];

        var marks = Mark(Story([]), [], vehicles: vehicles).Marks;

        Assert.That(marks.Select(mark => mark.Area), Is.EqualTo(new[] { whole, beside }));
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

    /// <summary>A bag has its name, after everybody, and one that has two names there has the surer one.</summary>
    [Test]
    public void AThing_IsMarkedLast_ByItsSurestName()
    {
        var man = Who(AMan) with { Area = Left, IsInABox = true, HasOwnBox = true };
        var found = new FoundMarks([Person(Left)], 1, [Person(Left)])
        {
            Things = [new(ThingKind.Handbag, Right, 0.6), new(ThingKind.Backpack, Right, 0.8)]
        };

        Assert.That(found.MarkStory(Story([man]))!.Marks.Select(mark => (mark.Kind, mark.Name, mark.Area)),
            Is.EqualTo(new[] { (MarkKind.Man, "", Left), (MarkKind.Thing, "backpack", Right) }));
    }

    /// <summary>However many things lie about, everybody still has a box.</summary>
    [Test]
    public void ManyThings_TakeNobodysBox()
    {
        var things = Enumerable.Range(0, 25).Select(at =>
            new SpottedThing(ThingKind.Bottle, new ViewArea(at * 0.04, 0.05, 0.03, 0.1), 0.9));
        var found = new FoundMarks([Person(Left), Person(Right)], 2, [Person(Left), Person(Right)])
        {
            Things = [.. things]
        };

        var marks = found.MarkStory(Story([]))!;

        Assert.That(marks.Marks.Take(2).Select(mark => mark.Area), Is.EquivalentTo(new[] { Left, Right }));
        Assert.That(marks.Marks, Has.Count.EqualTo(20));
    }

    /// <summary>With nothing found, or a finder that never looked, there are no marks at all.</summary>
    [Test]
    public void NothingFound_LeavesThePhotoPlain()
    {
        var story = Story([Who(AMan)]);

        Assert.That(Of([], 1).MarkStory(story), Is.Null);
        Assert.That(new FoundMarks([], 1, null).MarkStory(story), Is.Null);
    }

    /// <summary>Whoever may stand in somebody else's box is only a person there, without their clothes.</summary>
    [Test]
    public void SomebodyInADoubtfulBox_IsOnlyAPerson()
    {
        var man = Who(AMan) with { Area = Left, IsInABox = true };

        var marks = Mark(Story([man]), [Person(Left)]).Marks;

        Assert.That(marks.Select(mark => (mark.Area, mark.Name, mark.PersonAt)),
            Is.EqualTo(new[] { (Left, "person", (int?)null) }));
    }

    /// <summary>
    /// The long form says no place. One person alone has their clothes, and of more, or of one cut from a longer list,
    /// nobody can say whose is whose.
    /// </summary>
    [TestCase(1, 1, 0)]
    [TestCase(1, 2, null)]
    [TestCase(2, 2, null)]
    public void TheLongForm_KnowsOnlyOneWhoIsAlone(int boxes, int described, int? expected)
    {
        var read = Look([.. Enumerable.Repeat(Who(AMan).Seen, boxes)]);

        var marks = Of([.. new[] { Person(Right), Person(Left) }.Take(boxes)], boxes).MarkLook(read, described)!.Marks;

        Assert.That(marks.Select(mark => mark.PersonAt), Is.EqualTo(Enumerable.Repeat(expected, boxes)));
    }

    private static PhotoMarks Mark(StoryReading story, SpottedBox[] boxes, int sure = 1,
        SpottedBox[]? vehicles = null) => Of(boxes, sure, vehicles).MarkStory(story)!;

    private static FoundMarks Of(SpottedBox[] boxes, int sure, SpottedBox[]? vehicles = null) => new(
        [.. boxes.Where(box => box.Kind is SpottedKind.Person)], sure, [.. boxes, .. vehicles ?? []]);

    private static SpottedBox Person(ViewArea area) => new(SpottedKind.Person, area, 0.9);

    private static StoryReading Story(StoryPerson[] persons, params StoryOther[] others) =>
        new(persons.Length, false, persons, others, "", "");

    private static LookReading Look(params DescribedPerson[] persons) =>
        new(new PictureReading([], [], PeopleSeen.CannotTell, false), persons);
}
