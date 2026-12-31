using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Tracks;
using static Nagwag.Packs.Watch.Tests.Spotting.Tracks.FollowedStills;

namespace Nagwag.Packs.Watch.Tests.Spotting.Tracks;

/// <summary>
/// Who is the same one from one still to the next. Where that isn't sure, the one in the picture gets a new number or
/// is doubted, so that nobody new passes for somebody already read.
/// </summary>
public class LocalTrackerTests
{
    /// <summary>As many boxes before as after is no sign that they are the same ones.</summary>
    [Test]
    public void OneLeavesAsAnotherComes_GivesANewId()
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single().Id;

        var tracked = stills.At(0.5, Person(0.7));

        var comer = tracked.Tracks.Single(track => track.IsSeen);
        Assert.That(comer.Id, Is.Not.EqualTo(first));
        Assert.That(tracked.Tracks.Single(track => track.Id == first).IsSeen, Is.False);
        Assert.That(tracked.OutOfSight, Is.Empty);
    }

    /// <summary>One who stands still is one track, seen in each still and never doubted.</summary>
    [Test]
    public void TheSameOneStandingStill_KeepsItsId()
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single();

        var tracked = stills.At(0.5, Person(0.1));

        Assert.That(tracked.Tracks, Is.EqualTo(new[] { first }));
        Assert.That(first.IsSeen && !first.IsDoubted, Is.True);
        Assert.That(tracked.IsCertain, Is.True);
    }

    /// <summary>A walker keeps the number from still to still, and the track says where they are now.</summary>
    [Test]
    public void AWalker_KeepsTheId()
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single().Id;
        stills.At(0.5, Person(0.15));
        stills.At(1, Person(0.2));

        var walker = stills.At(1.5, Person(0.25)).Tracks.Single();

        Assert.That(walker.Id, Is.EqualTo(first));
        Assert.That(walker.Area, Is.EqualTo(Person(0.25).Area));
        Assert.That(walker.IsDoubted, Is.False);
    }

    /// <summary>
    /// The reach across is a quarter of a body height and one more for each second unseen, up to two and a half. Far
    /// enough to share nothing with where they were, whoever keeps the number is doubted.
    /// </summary>
    [TestCase(0.5, 0.26, true)]
    [TestCase(0.5, 0.28, false)]
    [TestCase(1.5, 0.48, true)]
    [TestCase(1.5, 0.5, false)]
    [TestCase(3.5, 0.65, true)]
    [TestCase(3.5, 0.67, false)]
    public void TheReachGrowsWithTime_AndStops(double second, double left, bool keeps)
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single().Id;

        var found = stills.At(second, Person(left)).Tracks.Single(track => track.IsSeen);

        Assert.That((found.Id == first, found.IsDoubted), Is.EqualTo((keeps, keeps)));
    }

    /// <summary>The same reach holds up and down, where a body height is the box's own height.</summary>
    [TestCase(0.38, true)]
    [TestCase(0.42, false)]
    public void TheReachHoldsUpAndDownToo(double top, bool keeps)
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1, 0.1)).Tracks.Single().Id;

        var found = stills.At(0.5, Person(0.1, top)).Tracks.Single(track => track.IsSeen);

        Assert.That(found.Id == first, Is.EqualTo(keeps));
    }

    /// <summary>A person never takes an animal's number, nor an animal a person's, in the very same place.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public void APersonNeverMatchesAnAnimal(bool personFirst)
    {
        var (before, after) = personFirst ? (Person(0.1), Animal(0.1)) : (Animal(0.1), Person(0.1));
        var stills = new FollowedStills();
        var first = stills.At(0, before).Tracks.Single().Id;

        var tracked = stills.At(0.5, after);

        var comer = tracked.Tracks.Single(track => track.IsSeen);
        Assert.That(comer.Id, Is.Not.EqualTo(first));
        Assert.That(comer.Kind, Is.EqualTo(after.Kind));
        Assert.That(tracked.Tracks, Has.Count.EqualTo(2));
    }

    /// <summary>
    /// A box that overlaps a track goes to it, though another track's middle is nearer; with both in question, both are
    /// doubted.
    /// </summary>
    [Test]
    public void OverlapGoesBeforeNearness()
    {
        var stills = new FollowedStills();
        var wide = Person(0.2, width: 0.4);
        var first = stills.At(0, wide, Person(0.64, width: 0.04)).Tracks.Single(track => track.Area == wide.Area).Id;

        var tracked = stills.At(1, Person(0.55));

        Assert.That(tracked.Tracks.Single(track => track.IsSeen).Id, Is.EqualTo(first));
        Assert.That(tracked.Tracks.Select(track => track.IsDoubted), Is.EqualTo(new[] { true, true }));
    }

    /// <summary>One box that could be either of two tracks doubts both.</summary>
    [Test]
    public void TwoTracksCloseToOneBox_AreBothDoubted()
    {
        var stills = new FollowedStills();
        stills.At(0, Person(0.1), Person(0.2));

        var tracked = stills.At(0.5, Person(0.15));

        Assert.That(tracked.Tracks.Count(track => track.IsSeen), Is.EqualTo(1));
        Assert.That(tracked.Tracks.Select(track => track.IsDoubted), Is.EqualTo(new[] { true, true }));
    }

    /// <summary>
    /// Two boxes that could both be one track: one keeps the number, the other gets a new one, and both are doubted.
    /// </summary>
    [Test]
    public void TwoBoxesCloseToOneTrack_AreBothDoubted()
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single().Id;

        var tracked = stills.At(0.5, Person(0.07), Person(0.13));

        Assert.That(tracked.Tracks.Select(track => track.Id), Has.Member(first).And.Unique);
        Assert.That(tracked.Tracks.Select(track => track.IsSeen), Is.EqualTo(new[] { true, true }));
        Assert.That(tracked.Tracks.Select(track => track.IsDoubted), Is.EqualTo(new[] { true, true }));
    }

    /// <summary>Where each box has one track that is clearly its own, nobody is doubted.</summary>
    [Test]
    public void TwoWhoStandApart_AreNotDoubted()
    {
        var stills = new FollowedStills();
        var before = stills.At(0, Person(0.1), Person(0.2)).Tracks;

        var tracked = stills.At(0.5, Person(0.2), Person(0.1));

        Assert.That(tracked.Tracks, Is.EqualTo(before));
        Assert.That(tracked.Tracks.Select(track => track.IsDoubted), Is.EqualTo(new[] { false, false }));
    }

    /// <summary>A box more than 1.3 times higher or lower than before is doubted, though its place fits.</summary>
    [TestCase(0.53, true)]
    [TestCase(0.51, false)]
    [TestCase(0.30, true)]
    [TestCase(0.32, false)]
    public void AHeightChange_RaisesDoubt(double height, bool doubted)
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single().Id;

        var found = stills.At(0.5, Person(0.1, 0.5 - height / 2, height)).Tracks.Single();

        Assert.That(found.Id, Is.EqualTo(first));
        Assert.That(found.IsDoubted, Is.EqualTo(doubted));
    }

    /// <summary>A doubt doesn't go away with a later still that fits well.</summary>
    [Test]
    public void ADoubt_StaysWithTheTrack()
    {
        var stills = new FollowedStills();
        stills.At(0, Person(0.1));
        stills.At(0.5, Person(0.1, 0.2, 0.6));

        var found = stills.At(1, Person(0.1, 0.2, 0.6)).Tracks.Single();

        Assert.That(found.IsDoubted, Is.True);
    }

    /// <summary>Something too faint for a box makes no track, and the still isn't certain.</summary>
    [Test]
    public void AFaintFind_MakesNoTrack_AndIsNotCertain()
    {
        var stills = new FollowedStills();

        var tracked = stills.Follow(0, [], callsForALook: true);

        Assert.That(tracked.Tracks, Is.Empty);
        Assert.That(tracked.CallsForALook, Is.True);
        Assert.That(tracked.IsCertain, Is.False);
    }

    /// <summary>Something faint keeps no track alive either, since it has no place.</summary>
    [Test]
    public void AFaintFind_KeepsNoTrackAlive()
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single().Id;
        stills.Follow(2, [], callsForALook: true);

        var tracked = stills.Follow(4.1, [], callsForALook: true);

        Assert.That(tracked.OutOfSight, Is.EqualTo(new[] { first }));
        Assert.That(tracked.Tracks, Is.Empty);
    }

    /// <summary>Sixteen are held, and a box there is no room for makes the still uncertain, each time.</summary>
    [TestCase(16, true)]
    [TestCase(17, false)]
    public void PastSixteen_ItSaysItIsNotCertain(int many, bool certain)
    {
        var stills = new FollowedStills();
        var people = Enumerable.Range(0, many).Select(step => Person(step * 0.055, width: 0.05)).ToArray();

        var first = stills.At(0, people);
        var again = stills.At(0.5, people);

        Assert.That(first.Tracks, Has.Count.EqualTo(16));
        Assert.That(first.IsCertain, Is.EqualTo(certain));
        Assert.That(again.Tracks.Select(track => track.Id), Is.EqualTo(first.Tracks.Select(track => track.Id)));
        Assert.That(again.IsCertain, Is.EqualTo(certain));
    }

    /// <summary>With room for one, a person takes it before an animal does.</summary>
    [Test]
    public void WhenThereIsNoRoom_APersonGoesBeforeAnAnimal()
    {
        var stills = new FollowedStills(new TrackLimits(mostTracks: 1));

        var tracked = stills.At(0, Animal(0.1), Person(0.6));

        Assert.That(tracked.Tracks.Select(track => track.Kind), Is.EqualTo(new[] { SpottedKind.Person }));
        Assert.That(tracked.IsCertain, Is.False);
    }
}
