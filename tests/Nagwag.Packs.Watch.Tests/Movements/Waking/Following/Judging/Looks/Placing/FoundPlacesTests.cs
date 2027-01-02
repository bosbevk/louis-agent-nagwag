using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Looks.Placing;

/// <summary>Where somebody is comes from the person finder's box, and a model's guess stays only without one.</summary>
public sealed class FoundPlacesTests
{
    private static readonly ViewArea AtTheLeft = new(0.05, 0.3, 0.2, 0.6);
    private static readonly ViewArea AtTheRight = new(0.75, 0.3, 0.2, 0.6);

    /// <summary>A box round the same place takes the model's one over, and is given to nobody else.</summary>
    [Test]
    public void ABoxAtTheSamePlace_TakesOver()
    {
        var places = new FoundPlaces([AtTheRight, AtTheLeft]);

        var placed = places.PlaceAlike([At(StorySpot.Middle, new ViewArea(0.07, 0.32, 0.2, 0.6))]).Single();

        Assert.That((placed.Area, placed.Spot, placed.IsInABox), Is.EqualTo((AtTheLeft, StorySpot.Left, true)));
        Assert.That(places.Left, Is.EqualTo(new[] { AtTheRight }));
    }

    /// <summary>
    /// Somebody sure whom the model has elsewhere is in the nearest box. A maybe stays where the model has them, since
    /// the box may be another's.
    /// </summary>
    [TestCase(true, StorySpot.Right)]
    [TestCase(false, StorySpot.Middle)]
    public void SomebodyElsewhere_GetsABoxOnlyWhenSure(bool isSure, StorySpot expected)
    {
        var places = new FoundPlaces([AtTheLeft, AtTheRight]);
        StoryPerson[] seen = [At(StorySpot.Middle, new ViewArea(0.55, 0.1, 0.05, 0.1))];

        var placed = isSure ? places.PlaceAll(seen, []) : places.PlaceAlike(seen);

        Assert.That((placed.Single().Spot, placed.Single().IsInABox), Is.EqualTo((expected, isSure)));
    }

    /// <summary>A box that is nearer to another whom the model described is no place for somebody sure.</summary>
    [Test]
    public void AnothersBox_IsLeftAlone()
    {
        var places = new FoundPlaces([AtTheRight]);

        var placed = places.PlaceAll([At(StorySpot.Middle, new ViewArea(0.45, 0.3, 0.1, 0.5))],
            [At(StorySpot.Right, new ViewArea(0.8, 0.3, 0.1, 0.3))]);

        Assert.That((placed.Single().Spot, places.Left.Count), Is.EqualTo((StorySpot.Middle, 1)));
    }

    /// <summary>
    /// A box can only be somebody's own where the model has them alone in that third of the photo, and the finder has
    /// one there.
    /// </summary>
    [TestCase(StorySpot.Left, StorySpot.Right, true)]
    [TestCase(StorySpot.Left, StorySpot.Left, false)]
    [TestCase(StorySpot.Left, StorySpot.CannotTell, false)]
    [TestCase(StorySpot.Middle, StorySpot.Middle, false)]
    public void TwoPeople_HaveABoxOfTheirOwn_OnlyWhereEachIsAlone(StorySpot first, StorySpot second, bool isOwn)
    {
        var placed = new FoundPlaces([AtTheLeft, AtTheRight]).PlaceAll([In(first), In(second)], []);

        Assert.That(placed.Select(person => (person.IsInABox, person.HasOwnBox)), Has.All.EqualTo((true, isOwn)));
    }

    /// <summary>The only box is the only person's wherever the model has them, unless it described another.</summary>
    [TestCase(false, true)]
    [TestCase(true, false)]
    public void TheOnlyBox_IsOfTheOnlyPerson(bool hasAnother, bool isOwn)
    {
        StoryPerson[] others = hasAnother ? [In(StorySpot.Middle)] : [];

        var placed = new FoundPlaces([AtTheLeft]).PlaceAll([In(StorySpot.Middle)], others).Single();

        Assert.That((placed.IsInABox, placed.HasOwnBox), Is.EqualTo((true, isOwn)));
    }

    private static StoryPerson In(StorySpot spot) => Who("man hoodie black none boots ?") with
    {
        Spot = spot,
        Area = null
    };

    private static StoryPerson At(
StorySpot spot, ViewArea area) => Who("man hoodie black none boots ?") with
{
    Spot = spot,
    Area = area
};
}
