using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Plain;

/// <summary>What the chat says of a visit reads like a story, and everybody sure is in it.</summary>
public sealed class StoryVoiceTests
{
    private const string One = "man jacket black none boots 1";
    private const string Another = "woman dress red none sandals 2";
    private const string Truck = "vehicle blue large";

    /// <summary>One person comes, goes and comes back, with no number and no "he".</summary>
    [Test]
    public void OnePerson_IsSomebodyAndThenThey()
    {
        var visit = new PlayedVisit();
        string[] told =
        [
            visit.Tell(Who(One, "walking", "walk along road")),
            visit.Tell(Who(One, "walking", "walk along road", spot: "right")),
            visit.Tell(),
            visit.Tell(),
            visit.Tell(Who(One, "standing", holds: "bag")),
            visit.Tell(Who(One, "leaving", spot: "left")),
            visit.Tell(),
            visit.Tell()
        ];

        Assert.That(told, Is.EqualTo(new[]
        {
            "Somebody in a black jacket is walking along the road, in the middle.", "", "",
            "They are gone. I didn't see which way they went.",
            "I think they are back, standing with a bag, in the middle.", "", "",
            "They have left."
        }));
    }

    /// <summary>What they hold is left out when it isn't clear what it is, and the bag beside it stays.</summary>
    [TestCase("something that isn't clear", "standing in the middle.")]
    [TestCase("unclear object", "standing in the middle.")]
    [TestCase("something that isn't clear, red backpack", "standing with a red backpack, in the middle.")]
    [TestCase("clear bottle", "standing with a clear bottle, in the middle.")]
    public void AThingThatIsNotClear_IsLeftOut(string holds, string told) =>
        Assert.That(new PlayedVisit().Tell(Who(One, "standing", holds: holds)),
            Is.EqualTo($"Somebody in a black jacket is {told}"));

    /// <summary>Whoever comes is told of with their clothes, as far as the photo shows those.</summary>
    [TestCase("jacket green", "Somebody in a green jacket is", "Somebody else, in a green jacket, is")]
    [TestCase("overall cannot_tell", "Somebody in an overall is", "Somebody else, in an overall, is")]
    [TestCase("cannot_tell red", "Somebody in red is", "Somebody else, in red, is")]
    [TestCase("other mixed", "Somebody is", "Somebody else is")]
    public void WhoeverComes_IsToldOfWithTheirClothes(string worn, string first, string second)
    {
        var comes = Who($"man {worn} cap boots ?", "standing");
        var beside = new PlayedVisit();
        beside.Tell(Who(Another, "standing", spot: "right"));

        Assert.That((new PlayedVisit().Tell(comes), beside.Tell(Who(Another, "standing", spot: "right"), comes)),
            Is.EqualTo(($"{first} standing in the middle.", $"{second} standing in the middle.")));
    }

    /// <summary>
    /// Somebody who couldn't be placed turns out to be one of before. They are told apart by clothes only, since "the
    /// one in the middle" is where they are themselves.
    /// </summary>
    [TestCase("woman dress red none sandals ?", "The one I couldn't place looks like the one in the black jacket.")]
    [TestCase("woman jacket black none sandals ?", "They look like the one from before.")]
    public void WhoTurnsOutToBeKnown_IsNeverToldByTheirPlace(string beside, string told)
    {
        var visit = new PlayedVisit();
        visit.Tell(Who(One, "standing"), Who(beside, "standing", spot: "right"));
        visit.Tell(Who(beside.Replace("?", "2"), "standing", spot: "right"));
        visit.Tell(Who(One.Replace("1", "else"), "standing"), Who(beside.Replace("?", "2"), "standing", spot: "right"));

        Assert.That(visit.Tell(Who(One, "standing"), Who(beside.Replace("?", "2"), "standing", spot: "right")),
            Is.EqualTo(told));
    }

    /// <summary>Two who do the same are told of together, and told apart by their clothes when one goes.</summary>
    [Test]
    public void TwoPeople_AreToldApartOnlyWhereTheyMustBe()
    {
        var visit = new PlayedVisit();
        var both = visit.Tell(Who(One, does: "walks along the road", spot: "left"),
            Who(Another, does: "walks along the road", spot: "right"));
        visit.Tell(Who(Another, spot: "right"));
        var oneGone = visit.Tell(Who(Another, spot: "right"));
        visit.Tell();

        Assert.Multiple(() =>
        {
            Assert.That(both, Is.EqualTo("Two people are walking along the road."));
            Assert.That(oneGone, Is.EqualTo("The one in the black jacket is gone. I didn't see which way they went."));
            Assert.That(visit.Tell(), Is.EqualTo("They are gone. I didn't see which way they went."));
        });
    }

    /// <summary>Each has their own words when they do different things, and both can go at once.</summary>
    [Test]
    public void TwoWhoDoDifferentThings_AreEachToldOf()
    {
        var visit = new PlayedVisit();
        var came = visit.Tell(Who(One, does: "walks along the road", spot: "left"),
            Who(Another, "standing", spot: "right"));
        visit.Tell();

        Assert.Multiple(() =>
        {
            Assert.That(came, Is.EqualTo("Two people are there. One is walking along the road, on the left, and one " +
                                         "is standing on the right."));
            Assert.That(visit.Tell(), Is.EqualTo("Both of them are gone. I didn't see which way they went."));
        });
    }

    /// <summary>Dressed alike they go by their place, and by a number only when nothing else is known.</summary>
    [TestCase("left", "The one on the left is gone. I didn't see which way they went.")]
    [TestCase("right", "Person 1 is gone. I didn't see which way they went.")]
    public void DressedAlike_TheyGoByTheirPlaceAndThenByNumber(string spot, string told)
    {
        var visit = new PlayedVisit();
        visit.Tell(Who("man jacket black cap boots 1", spot: spot),
            Who("woman jacket black none sandals 2", spot: "right"));
        visit.Tell(Who("woman jacket black none sandals 2", spot: "right"));

        Assert.That(visit.Tell(Who("woman jacket black none sandals 2", spot: "right")), Is.EqualTo(told));
    }

    /// <summary>One more is somebody else, and a person nobody can place is told of as sure as anybody.</summary>
    [Test]
    public void OneMore_IsSomebodyElse()
    {
        var visit = new PlayedVisit();
        visit.Tell(Who(One, "standing", spot: "left"));
        var more = visit.Tell(Who(One, "standing", spot: "left"), Who(Another, "bent_down", "looks into the car"));

        Assert.That(more, Is.EqualTo(
            "Somebody else, in a red dress, is bent down and looking into the car, in the middle."));
    }

    /// <summary>Other clothes are said as a doubt, and never as somebody known.</summary>
    [Test]
    public void OtherClothes_MayBeSomebodyElse()
    {
        var visit = new PlayedVisit();
        visit.Tell(Who("man jacket black cannot_tell cannot_tell 1", "standing"));
        var doubt = visit.Tell(Who("man shirt red cannot_tell cannot_tell 1", "standing"));

        Assert.That(doubt, Is.EqualTo(
            "They are wearing a red shirt now, not a black jacket. It may be somebody else."));
    }

    /// <summary>
    /// A parked truck is told of once, however often a photo leaves it out. When it drives off that is told, which says
    /// that it is gone as well, and when it is there again that is told too.
    /// </summary>
    [Test]
    public void AParkedTruck_IsToldOnceUntilItDrivesOff()
    {
        var visit = new PlayedVisit();
        var parked = What(Truck, "blue truck", "park beside the fence");
        string[] told =
        [
            visit.Tell(parked), visit.Tell(), visit.Tell(), visit.Tell(parked), visit.Tell(parked),
            visit.Tell(What(Truck, "blue truck", "drives away")), visit.Tell(), visit.Tell(),
            visit.Tell(parked)
        ];

        Assert.That(told, Is.EqualTo(new[]
        {
            "A blue truck is parked on the left.", "", "", "", "",
            "The blue truck is driving away, on the left.", "", "",
            "I think the blue truck is back, parked on the left."
        }));
    }

    /// <summary>A car that arrives is told, and again once it stands parked.</summary>
    [Test]
    public void ACarThatArrives_IsToldUntilItParks()
    {
        var visit = new PlayedVisit();
        string[] told =
        [
            visit.Tell(What("vehicle grey medium", "car", "drives into the driveway")),
            visit.Tell(What("vehicle grey medium", "car", "parked")),
            visit.Tell(What("vehicle grey medium", "car", "parked")),
            visit.Tell(What("vehicle grey medium", "car", "drives away"))
        ];

        Assert.That(told, Is.EqualTo(new[]
        {
            "A grey car is driving into the driveway, on the left.", "The car is parked on the left now.", "",
            "The car is driving away, on the left."
        }));
    }

    /// <summary>An animal is told of as it comes and goes.</summary>
    [Test]
    public void AnAnimal_ComesAndGoes()
    {
        var visit = new PlayedVisit();
        var dog = What("dog brown medium", "dog", "runs");
        string[] told = [visit.Tell(dog), visit.Tell(), visit.Tell(), visit.Tell(dog)];

        Assert.That(told, Is.EqualTo(new[]
        {
            "A brown dog is running on the left.", "", "The dog is gone.",
            "I think the dog is back, running on the left."
        }));
    }

    /// <summary>Whoever stays is told of once more, until they do something else or somebody comes.</summary>
    [Test]
    public void WhoeverStays_IsToldOnce()
    {
        var visit = new PlayedVisit();
        visit.Tell(Who(One, "standing"));
        var still = visit.TakeStillThere();
        visit.Tell(Who(One, "standing"));
        var again = visit.TakeStillThere();
        visit.Tell(Who(One, "sitting"));

        Assert.Multiple(() =>
        {
            Assert.That(still, Is.EqualTo("They are still there, standing in the middle."));
            Assert.That(again, Is.Empty);
            Assert.That(visit.TakeStillThere(), Is.EqualTo("They are still there, sitting in the middle."));
        });
    }

    /// <summary>Whoever the last look missed isn't said to be there, and with others each is told of.</summary>
    [Test]
    public void OnlyWhoeverWasSeen_IsStillThere()
    {
        var visit = new PlayedVisit();
        visit.Tell(Who(One, "standing", spot: "left"), Who(Another, "sitting", spot: "right"));
        var two = visit.TakeStillThere();
        visit.Tell();

        Assert.Multiple(() =>
        {
            Assert.That(two, Is.EqualTo("Two people are still there. One is standing on the left, and one is " +
                                        "sitting on the right."));
            Assert.That(visit.TakeStillThere(), Is.Empty);
        });
    }
}
