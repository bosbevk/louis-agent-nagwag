using Nagwag.Devices.Contract.Health;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Tests.Movements.Waking;

namespace Nagwag.Packs.Watch.Tests.Movements.Holding;

/// <summary>
/// The AI that is woken looks through a real camera, whose heat the Eye itself guards. All else that holds a photo back
/// holds it there too.
/// </summary>
public sealed class RealCameraTests
{
    /// <summary>What an Eye with a real camera says of itself.</summary>
    private static HealthRead Real => EventPhotosRig.HealthWith([DevicePart.HeadPosition], EventPhotosRig.AnEvent());

    /// <summary>It is asked at the first look and at the next one of a visit, in the event it had already.</summary>
    [Test]
    public async Task ItIsAsked_AndThePersonHearsWhatWasSeen()
    {
        await using var rig = new AwakeRig(opening: Real);
        rig.MoveWithNoNewEvent();
        await rig.UntilToldAsync(1);
        rig.Clock.Advance(rig.Limits.LookAgainAfter);
        rig.MoveWithNoNewEvent();
        await rig.UntilToldAsync(2);

        Assert.That(rig.Told.Select(news => (news.Said, news.HasPhoto, news.Why)), Is.EqualTo(
            Enumerable.Repeat(("A man sits at the desk.", true, (NoLook?)null), 2)));
    }

    /// <summary>What holds a photo back does so at a real camera too, right before the ask.</summary>
    [TestCase("opening unread", nameof(PhotoHold.OpeningUnread))]
    [TestCase("health unread", nameof(PhotoHold.HealthUnread))]
    [TestCase("another Eye", nameof(PhotoHold.AnotherEye))]
    [TestCase("quiet", nameof(PhotoHold.Quiet))]
    [TestCase("opens by itself", nameof(PhotoHold.RealCamera))]
    [TestCase("nothing", null)]
    public async Task EveryOtherHold_StillHolds(string what, string? hold)
    {
        var unread = HealthRead.Unread(new TimeoutException());
        var now = what switch
        {
            "health unread" => unread,
            "another Eye" => EventPhotosRig.Pretend,
            _ => Real
        };
        var held = new PhotoLock(what == "opening unread" ? unread : Real, () => Task.FromResult(now),
            opensByItself: what == "opens by itself");
        var attempt = new PhotoAttempt(held, () => what == "quiet");

        var mayAsk = await attempt.MayAskAsync(CancellationToken.None);

        Assert.That((mayAsk, attempt.Hold?.ToString()), Is.EqualTo((hold is null, hold)));
    }

    /// <summary>The hour's limit counts there as well: past it no model is asked, and the person hears why.</summary>
    [Test]
    public async Task TheHoursLimit_StillHolds()
    {
        var limits = WakeLimits.Default with { Looks = new LookLimits(MostAnHour: 1, KeptForNewVisits: 0) };
        await using var rig = new AwakeRig(limits, opening: Real);
        rig.Move();
        await rig.UntilWokenAsync(1);
        rig.MoveAfter(minutes: 2);
        await rig.UntilToldAsync(2);

        Assert.That((rig.Calls.Count, rig.Told[1].Why), Is.EqualTo((1, (NoLook?)NoLook.HourFull)));
    }
}
