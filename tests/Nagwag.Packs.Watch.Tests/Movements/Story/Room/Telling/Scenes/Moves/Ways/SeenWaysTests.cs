using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;
using Nagwag.Packs.Watch.Spotting.Boxes;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes.Moves.Ways.BoxesOnPhotos;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes.Moves.Ways;

/// <summary>The way each person went, by boxes alone. A way that isn't sure is never told.</summary>
public sealed class SeenWaysTests
{
    /// <summary>Each of the four ways, and standing with a box that sways.</summary>
    [Test]
    public void OnePerson_GoesTheirWay()
    {
        string[][] told =
        [
            Tell(InARow(6, photo => [Person(20 + 6 * photo)])),
            Tell(InARow(6, photo => [Person(80 - 6 * photo)])),
            Tell(InARow(6, photo => [Person(50, 60 + 4 * photo, 20 + 4 * photo)])),
            Tell(InARow(6, photo => [Person(50, 80 - 4 * photo, 40 - 4 * photo)])),
            Tell(InARow(6, photo => [Person(50 + photo % 2, width: 8 + photo % 3)]))
        ];

        Assert.That(told, Is.EqualTo(new[] { ["Right"], ["Left"], ["Nearer"], ["Further"], new[] { "still" } }));
    }

    /// <summary>Who walks across and away at once does both, though no single step makes them much smaller.</summary>
    [Test]
    public void AcrossAndAway_IsToldAsBoth() => Assert.That(
        Tell(InARow(12, photo => [Person(20 + 4 * photo, 90 - photo, 60 - photo)])),
        Is.EqualTo(new[] { "Right Further" }));

    /// <summary>
    /// The finder's own boxes for two pretend people on one picture: one walks to the right and one to the left. Each
    /// alone has their way, and on the same photos they cross near the end, where the one in front hides the other.
    /// </summary>
    [Test]
    public void RealBoxes_TellEachWay()
    {
        SpottedBox[] one =
        [
            Person(9.5, 96.0, 59.5, 10.9), Person(18.1, 94.1, 57.2, 10.5), Person(26.6, 92.5, 54.8, 10.3),
            Person(35.3, 90.9, 52.8, 9.9), Person(43.8, 89.3, 50.8, 9.7), Person(48.1, 88.4, 49.7, 9.3),
            Person(50.5, 87.0, 39.5, 5.3), Person(57.3, 87.4, 48.2, 7.9)
        ];
        SpottedBox[] other =
        [
            Person(93.7, 97.2, 60.0, 8.3), Person(85.9, 95.6, 58.0, 7.9), Person(77.9, 94.6, 57.0, 7.5),
            Person(70.2, 93.5, 54.8, 7.5), Person(62.4, 92.5, 53.7, 7.3), Person(58.5, 91.9, 53.0, 7.4),
            Person(54.6, 91.5, 52.4, 7.1), Person(50.7, 91.0, 51.7, 6.9)
        ];

        Assert.That(Tell(InARow(5, photo => [one[photo], other[photo]])),
            Is.EqualTo(new[] { "Right Further", "Left" }));
        Assert.That(Tell(InARow(8, photo => [other[photo], one[photo]])), Is.EqualTo(new[] { "?", "?" }));
    }

    /// <summary>
    /// Whoever comes in at the side is at first an arm, then a whole person. Their box grows, and they come no nearer.
    /// </summary>
    [Test]
    public void ABoxCutByTheEdge_ComesNoNearer()
    {
        var told = Tell(
        [
            Photo(0, Person(0, 60, 15)), Photo(1, Person(2, 80, 38)), Photo(2, Person(9)), Photo(3, Person(16)),
            Photo(4, Person(23))
        ]);

        Assert.That(told, Is.EqualTo(new[] { "Right" }));
    }

    /// <summary>Two who walk the same way, one behind the other, each keep their own box.</summary>
    [Test]
    public void TwoInARow_BothGoTheSameWay()
    {
        var ways = SeenWays.Find(InARow(8, photo => [Person(25 + 7 * photo), Person(10 + 7 * photo)]));

        Assert.That(ways.Select(way => (Math.Round(way.Points[0].Middle, 2), Math.Round(way.Points[^1].Middle, 2))),
            Is.EquivalentTo(new[] { (0.25, 0.74), (0.1, 0.59) }));
        Assert.That(Tell(InARow(8, photo => [Person(25 + 7 * photo), Person(10 + 7 * photo)])),
            Is.EqualTo(new[] { "Right", "Right" }));
    }

    /// <summary>One walks past far from another who stands. Neither takes the other's way.</summary>
    [Test]
    public void OneStandsAndOneWalks_EachHasTheirOwn() => Assert.That(
        Tell(InARow(6, photo => [Person(85), Person(20 + 6 * photo)])), Is.EqualTo(new[] { "still", "Right" }));

    /// <summary>
    /// Two who cross get no way, whether a photo shows them close, shows one box for both, or none of it.
    /// </summary>
    [TestCase(6, 2)]
    [TestCase(7, 2)]
    [TestCase(10, 2)]
    [TestCase(10, 5)]
    [TestCase(3, 1)]
    public void TwoWhoCross_GetNoWay(int step, int hidden)
    {
        var count = 60 / step + 1;
        var told = Tell(InARow(count, photo =>
        {
            var (one, other) = (20 + step * photo, 80 - step * photo);
            return Math.Abs(one - other) < hidden ? [Person(one)] : [Person(one), Person(other)];
        }));

        Assert.That(told, Is.EqualTo(new[] { "?", "?" }));
    }

    /// <summary>Two who meet and each turn back look the same as two who crossed, so they get none either.</summary>
    [Test]
    public void TwoWhoMeetAndTurnBack_GetNoWay()
    {
        var told = Tell(InARow(11, photo =>
        {
            var far = 5 * (5 - Math.Abs(photo - 5));
            return [Person(20 + far), Person(74 - far)];
        }));

        Assert.That(told, Is.EqualTo(new[] { "?", "?" }));
    }

    /// <summary>A photo that is missing, late or not looked at, or one without their box, breaks no walk.</summary>
    [Test]
    public void MissingPhotos_BreakNoWalk()
    {
        var photos = InARow(8, photo => photo == 5 ? [] : [Person(20 + 6 * photo)]).ToList();
        photos[3] = NotLookedAt(3);
        photos[4] = new FoundAt(At(4), null);
        photos.Reverse();

        Assert.That(Tell(photos), Is.EqualTo(new[] { "Right" }));
    }

    /// <summary>Fewer than three photos with them don't tell, and that isn't the same as standing still.</summary>
    [Test]
    public void TooFewPhotos_CantTell()
    {
        var way = SeenWays.Find([Photo(0, Person(50)), NotLookedAt(1), Photo(2, Person(50))]).Single();

        Assert.That((way.CanTell, way.HasStayed), Is.EqualTo((false, false)));
        Assert.That(SeenWays.Find([]), Is.Empty);
    }

    /// <summary>
    /// One walk over three packets is one walk, which begins where it began. A photo handed in twice counts once.
    /// </summary>
    [Test]
    public void OneWalkOverPackets_IsOneWalk()
    {
        var photos = InARow(18, photo => [Person(8 + 5 * photo)]);

        var way = SeenWays.Find([.. photos, .. photos.Take(6)]).Single();

        Assert.That((way.Legs.Count, way.Legs[0].From.At, way.NewestAt), Is.EqualTo((1, At(0), At(17))));
        Assert.That(way.Newest.Area, Is.EqualTo(Person(93).Area));
    }

    /// <summary>Who walks out of view and who comes behind them are two, and both ways are known.</summary>
    [Test]
    public void WhoComesBehindOneWhoLeft_IsNotThem() => Assert.That(
        Tell(InARow(9, photo => 75 + 6 * photo > 101
            ? [Person(50 + 6 * photo)]
            : [Person(75 + 6 * photo), Person(50 + 6 * photo)])),
        Is.EqualTo(new[] { "Right", "Right" }));

    /// <summary>Somebody seen again after long is somebody new, since nothing says who it is.</summary>
    [Test]
    public void SeenAgainAfterLong_IsSomebodyNew() => Assert.That(
        Tell(InARow(20, photo => photo is > 3 and < 14 ? [] : [Person(photo < 9 ? 30 : 50)])),
        Is.EqualTo(new[] { "still", "still" }));

    /// <summary>Whoever may as well be the animal they are drawn in gets no way.</summary>
    [Test]
    public void WhoMayBeAnAnimal_GetsNoWay() => Assert.That(
        Tell(InARow(5, photo => [Person(20 + 6 * photo) with { MayBeAnimal = true }])), Is.EqualTo(new[] { "?" }));

    /// <summary>Animals aren't followed.</summary>
    [Test]
    public void AnAnimal_IsLeftOut() => Assert.That(
        Tell(InARow(5, photo => [Person(20 + 6 * photo) with { Kind = SpottedKind.Animal }])), Is.Empty);
}
