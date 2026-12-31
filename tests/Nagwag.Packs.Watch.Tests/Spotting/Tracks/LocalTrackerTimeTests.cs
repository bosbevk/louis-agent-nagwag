using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Tracks;
using static Nagwag.Packs.Watch.Tests.Spotting.Tracks.FollowedStills;

namespace Nagwag.Packs.Watch.Tests.Spotting.Tracks;

/// <summary>
/// What time does to a track: it ends when unseen too long, a look that failed or came out of turn changes nothing, a
/// new visit starts clean, and somebody found only now and then by the short look stays one.
/// </summary>
public class LocalTrackerTimeTests
{
    /// <summary>A track ends once it is unseen for longer than four seconds, and is told as out of sight.</summary>
    [TestCase(4, false)]
    [TestCase(4.1, true)]
    public void UnseenLongerThanFourSeconds_ATrackEnds(double second, bool ends)
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single().Id;

        var tracked = stills.At(second);

        Assert.That(tracked.OutOfSight, Is.EqualTo(ends ? new[] { first } : []));
        Assert.That(tracked.Tracks, Has.Count.EqualTo(ends ? 0 : 1));
    }

    /// <summary>
    /// Stills 3.5 seconds apart still find the same one without a doubt. Past four seconds apart every track is
    /// doubted, so no pace that slow is of use.
    /// </summary>
    [TestCase(3.5, false)]
    [TestCase(4.05, true)]
    public void StillsSoFarApart_KeepTheId_DoubtedOnlyPastFourSeconds(double apart, bool isDoubted)
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single().Id;
        stills.At(apart, Person(0.1));

        var tracked = stills.At(2 * apart, Person(0.1));

        Assert.That(tracked.Tracks.Select(track => (track.Id, track.IsDoubted)),
            Is.EqualTo(new[] { (first, isDoubted) }));
        Assert.That(tracked.OutOfSight, Is.Empty);
    }

    /// <summary>A still with no box only says that none was found, so the track is held.</summary>
    [Test]
    public void AStillWithNoBox_KeepsTheTrack()
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single();

        var tracked = stills.At(0.5);

        var expected = first with { IsSeen = false, Unseen = TimeSpan.FromSeconds(0.5) };
        Assert.That(tracked.Tracks, Is.EqualTo(new[] { expected }));
        Assert.That(tracked.OutOfSight, Is.Empty);
    }

    /// <summary>An ended number is never given again, even to the very same box.</summary>
    [Test]
    public void AnEndedId_IsNeverUsedAgain()
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single().Id;

        var ended = stills.At(5);
        var tracked = stills.At(5.5, Person(0.1));

        Assert.That(ended.OutOfSight, Is.EqualTo(new[] { first }));
        Assert.That(tracked.Tracks.Single().Id, Is.Not.EqualTo(first));
    }

    /// <summary>A look that failed is told as failed, with why, and no track changes.</summary>
    [TestCase(SpotterFailure.Busy)]
    [TestCase(SpotterFailure.TooSlow)]
    [TestCase(SpotterFailure.Stuck)]
    [TestCase(SpotterFailure.Failed)]
    public void AFailedLook_ChangesNoTrack_AndIsSaid(SpotterFailure why)
    {
        var stills = new FollowedStills();
        var before = stills.At(0, Person(0.1), Animal(0.6)).Tracks;

        var tracked = stills.Failed(0.5, why);

        var half = TimeSpan.FromSeconds(0.5);
        Assert.That(tracked.Failed, Is.EqualTo(why));
        Assert.That(tracked.IsCertain, Is.False);
        Assert.That(tracked.OutOfSight, Is.Empty);
        Assert.That(tracked.Tracks,
            Is.EqualTo(before.Select(track => track with { IsSeen = false, Unseen = half })));
    }

    /// <summary>
    /// A failed look saw nothing, so it counts against nobody: found again after it, a track keeps its number, doubted.
    /// Past the longest time unseen the next look that works ends it all the same.
    /// </summary>
    [TestCase(5.5, false)]
    [TestCase(10.5, true)]
    public void FailedLooks_CountAgainstNobody_UntilTheLongestTime(double second, bool ends)
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single().Id;

        var failed = stills.Failed(second - 0.5);
        var tracked = stills.At(second, Person(0.1));

        Assert.That(failed.Tracks.Select(track => track.Id), Is.EqualTo(new[] { first }));
        Assert.That(failed.OutOfSight, Is.Empty);
        Assert.That(tracked.OutOfSight, Is.EqualTo(ends ? new[] { first } : []));
        Assert.That(tracked.Tracks.Single().Id == first, Is.Not.EqualTo(ends));
        Assert.That(tracked.Tracks.Single().IsDoubted, Is.Not.EqualTo(ends));
    }

    /// <summary>
    /// A busy spotter refuses a later still while it still looks at an earlier one, whose answer must still count.
    /// </summary>
    [Test]
    public void AFailedLookAtALaterStill_DoesNotRefuseTheEarlierAnswer()
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single().Id;
        stills.Failed(1);

        var tracked = stills.At(0.5, Person(0.1));

        Assert.That(tracked.IsOutOfTurn, Is.False);
        Assert.That(tracked.Tracks.Single(track => track.IsSeen).Id, Is.EqualTo(first));
    }

    /// <summary>A still no later than the last one followed changes nothing and is said to be out of turn.</summary>
    [TestCase(1)]
    [TestCase(0.5)]
    [TestCase(-1)]
    public void AStillOutOfTurn_ChangesNothing(double second)
    {
        var stills = new FollowedStills();
        stills.At(0, Person(0.1));
        var before = stills.At(1, Person(0.1)).Tracks.Single();

        var refused = stills.At(second, Person(0.7));
        var next = stills.At(1.5, Person(0.1));

        Assert.That(refused.IsOutOfTurn, Is.True);
        Assert.That(refused.IsCertain, Is.False);
        Assert.That(refused.Tracks.Select(track => (track.Id, track.Area, track.IsSeen)),
            Is.EqualTo(new[] { (before.Id, before.Area, false) }));
        Assert.That(next.Tracks, Is.EqualTo(new[] { before }));
    }

    /// <summary>A new visit holds none of the old tracks and uses none of their numbers.</summary>
    [Test]
    public void Clear_StartsANewVisit()
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single().Id;

        stills.Clear(0.2);
        var tracked = stills.At(0.5, Person(0.1));

        Assert.That(tracked.Tracks.Single().Id, Is.Not.EqualTo(first));
        Assert.That(tracked.OutOfSight, Is.Empty);
    }

    /// <summary>
    /// A late answer of the visit before can't make a track in the new one, whether or not a later still of that visit
    /// was followed.
    /// </summary>
    [TestCase(0.5)]
    [TestCase(1.5)]
    public void Clear_RefusesAStillTakenBeforeIt(double second)
    {
        var stills = new FollowedStills();
        stills.At(1, Person(0.1));

        stills.Clear(2);
        var tracked = stills.At(second, Person(0.1));

        Assert.That(tracked.IsOutOfTurn, Is.True);
        Assert.That(tracked.Tracks, Is.Empty);
    }

    /// <summary>
    /// The short look goes through one piece in turn, so somebody too narrow for the whole view is found only when
    /// their piece comes round. Half a second apart, they are one track all along, walking, never doubted, beside one
    /// found every time. At the right edge one piece of the five holds them, a little further in two do.
    /// </summary>
    [TestCase(0.9)]
    [TestCase(0.76)]
    public void SomebodyTheShortLookFindsNowAndThen_StaysOne(double left)
    {
        var stills = new FollowedStills();
        int[] piecesInTurn = [0, 2, 4, 1, 3];

        var followed = Enumerable.Range(0, 16).Select(step =>
        {
            var piece = piecesInTurn[step % piecesInTurn.Length];
            var near = Person(0.1);
            var far = Person(left - step * 0.004, 0.4, 0.1, 0.03);
            SpottedBox[] boxes = Piece(piece).WouldShow(far.Area) ? [near, far] : [near];
            return stills.Short(step * 0.5, piece, boxes);
        }).ToList();

        var tracks = followed.SelectMany(still => still.Tracks).ToList();
        Assert.That(followed.SelectMany(still => still.OutOfSight), Is.Empty);
        Assert.That(tracks.Select(track => track.Id).Distinct(), Is.EqualTo(new long[] { 1, 2 }));
        Assert.That(tracks.Where(track => track.IsDoubted), Is.Empty);
        Assert.That(followed.Count(still => still.Tracks.Count(track => track.IsSeen) == 2), Is.InRange(3, 7));
    }
}
