using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Tracks;
using static Nagwag.Packs.Watch.Tests.Spotting.Tracks.FollowedStills;

namespace Nagwag.Packs.Watch.Tests.Spotting.Tracks;

/// <summary>
/// Being unseen counts against a track only where somebody looked closely enough to find it, and past ten seconds
/// whatever was looked at.
/// </summary>
public class LocalTrackerUnseenTests
{
    /// <summary>The left third of the view, where nobody in these tests stands.</summary>
    private static readonly ViewArea Elsewhere = new(0, 0, 0.33, 1);

    /// <summary>The right third of the view, where the small one stands.</summary>
    private static readonly ViewArea There = new(0.67, 0, 0.33, 1);

    /// <summary>Looks that never went near somebody small end nothing, however many there are.</summary>
    [Test]
    public void SomebodySmall_WhereNobodyLookedClosely_IsHeld()
    {
        var stills = new FollowedStills();
        var small = stills.At(0, Person(0.9, 0.4, 0.1, 0.03)).Tracks.Single().Id;

        for (var second = 0.5; second <= 9.5; second += 0.5)
            stills.Quick(second, Elsewhere);
        var tracked = stills.Quick(10, Elsewhere);

        Assert.That(tracked.Tracks.Select(track => track.Id), Is.EqualTo(new[] { small }));
        Assert.That(tracked.OutOfSight, Is.Empty);
    }

    /// <summary>The first close look that would have shown somebody small ends a track unseen for too long.</summary>
    [Test]
    public void SomebodySmall_NotFoundInACloseLook_Ends()
    {
        var stills = new FollowedStills();
        var small = stills.At(0, Person(0.9, 0.4, 0.1, 0.03)).Tracks.Single().Id;
        var before = stills.Quick(4.5, Elsewhere);

        var tracked = stills.Quick(5, There);

        Assert.That(before.OutOfSight, Is.Empty);
        Assert.That(tracked.OutOfSight, Is.EqualTo(new[] { small }));
    }

    /// <summary>A close look that misses early on leaves the track time, and only another such miss ends it.</summary>
    [Test]
    public void AnEarlyMiss_StartsNoCount()
    {
        var stills = new FollowedStills();
        var small = stills.At(0, Person(0.9, 0.4, 0.1, 0.03)).Tracks.Single().Id;
        stills.Quick(1, There);

        var tracked = stills.Quick(6, Elsewhere);
        var ended = stills.Quick(6.5, There);

        Assert.That(tracked.OutOfSight, Is.Empty);
        Assert.That(ended.OutOfSight, Is.EqualTo(new[] { small }));
    }

    /// <summary>Any look would show somebody large, so their track ends in its time.</summary>
    [Test]
    public void SomebodyLarge_EndsWhereverTheCloseLookWas()
    {
        var stills = new FollowedStills();
        var large = stills.At(0, Person(0.8)).Tracks.Single().Id;

        var tracked = stills.Quick(4.1, Elsewhere);

        Assert.That(tracked.OutOfSight, Is.EqualTo(new[] { large }));
    }

    /// <summary>Nobody is held for ever: past ten seconds a track ends, whatever was looked at.</summary>
    [Test]
    public void UnseenPastTenSeconds_ATrackEnds_ThoughNobodyLookedThere()
    {
        var stills = new FollowedStills();
        var small = stills.At(0, Person(0.9, 0.4, 0.1, 0.03)).Tracks.Single().Id;
        var before = stills.Quick(10, Elsewhere);

        var tracked = stills.Quick(10.1, Elsewhere, Person(0.9, 0.4, 0.1, 0.03));

        Assert.That(before.OutOfSight, Is.Empty);
        Assert.That(tracked.OutOfSight, Is.EqualTo(new[] { small }));
        Assert.That(tracked.Tracks.Single().Id, Is.Not.EqualTo(small));
    }

    /// <summary>
    /// Somebody found again keeps their number, and it is doubted when they were unseen so long that another could
    /// have come.
    /// </summary>
    [TestCase(4, false)]
    [TestCase(4.5, true)]
    public void FoundAgain_KeepsItsId_AndIsDoubtedAfterALongTime(double second, bool isDoubted)
    {
        var stills = new FollowedStills();
        var small = stills.At(0, Person(0.9, 0.4, 0.1, 0.03)).Tracks.Single().Id;

        var tracked = stills.Quick(second, There, Person(0.9, 0.4, 0.1, 0.03)).Tracks.Single();

        Assert.That((tracked.Id, tracked.IsDoubted), Is.EqualTo((small, isDoubted)));
    }

    /// <summary>A tighter bound on the longest time unseen is kept to.</summary>
    [Test]
    public void TheLongestTimeUnseen_IsTheLimits()
    {
        var stills = new FollowedStills(new TrackLimits(longestUnseen: TimeSpan.FromSeconds(6)));
        var small = stills.At(0, Person(0.9, 0.4, 0.1, 0.03)).Tracks.Single().Id;

        Assert.That(stills.Quick(6, Elsewhere).OutOfSight, Is.Empty);
        Assert.That(stills.Quick(6.1, Elsewhere).OutOfSight, Is.EqualTo(new[] { small }));
    }
}
