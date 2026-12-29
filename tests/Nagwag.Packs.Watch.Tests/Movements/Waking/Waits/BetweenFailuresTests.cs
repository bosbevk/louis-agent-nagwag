using System.Net;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following;
using Nagwag.Testing.Clocks;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Waits;

/// <summary>
/// Between two looks that failed there is always a real wait, whatever fails and whatever the sensors do, so the loop
/// never runs round and round.
/// </summary>
public sealed class BetweenFailuresTests
{
    /// <summary>What may keep a look from coming to something.</summary>
    public enum Fault
    {
        Hold,
        Photo,
        Reading,
        Throw
    }

    /// <summary>
    /// The clock stands still while the sensors drop and answer fifty times and something moves each time: one look
    /// fails, and no other. Once the clock moved comes the next one, and only that.
    /// </summary>
    [Test]
    public async Task WhileTheClockStandsStill_NoLookFollowsAFailedOne([Values] Fault fault, [Values] bool isNoticing)
    {
        var then = isNoticing ? SensorsNow.Notices : SensorsNow.Nothing;
        await using var visit = new FollowRig();
        var rig = visit.Rig;
        rig.Watch.Hear(then);
        Break(visit, fault);
        rig.Move();
        await rig.UntilAsync(() => Fails(visit) == 1, "The first failure");

        await FlapAsync(rig, then);
        Assert.That(Fails(visit), Is.EqualTo(1), "with no time gone by");

        rig.Clock.Advance(TimeSpan.FromSeconds(10));
        await rig.UntilAsync(() => Fails(visit) == 2, "The next look");
        await FlapAsync(rig, then);
        Assert.That(Fails(visit), Is.EqualTo(2));
    }

    /// <summary>A wait of less than a millisecond is a wait too, also on a clock that stands still.</summary>
    [Test]
    public async Task AWaitShorterThanAMillisecond_IsWaitedFor()
    {
        var clock = new DeadlineClock(EventPhotosRig.Began);
        var notices = new HeardNotices(clock);

        var waiting = notices.WaitForMoreAsync(TimeSpan.FromMilliseconds(0.5), CancellationToken.None);
        await Task.Delay(TimeSpan.FromMilliseconds(50));

        Assert.That(waiting.IsCompleted, Is.False);
        clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.That(await waiting, Is.True);
    }

    private static int Fails(FollowRig visit) => visit.Rig.Log.Lines.Count(line =>
        line.Text.StartsWith("Nobody looked at", StringComparison.Ordinal));

    private static void Break(FollowRig visit, Fault fault)
    {
        switch (fault)
        {
            case Fault.Hold:
                visit.Rig.ReadHealth = () => Task.FromResult(HealthRead.Unread(new TimeoutException()));
                break;
            case Fault.Photo:
                visit.Camera.LosesPhotos = int.MaxValue;
                break;
            case Fault.Reading:
                visit.Fail(new HttpRequestException(null, null, HttpStatusCode.InternalServerError));
                break;
            default:
                visit.Rig.Person = _ => throw new InvalidOperationException();
                break;
        }
    }

    private static async Task FlapAsync(AwakeRig rig, SensorsNow then)
    {
        for (var time = 0; time < 50; time++)
        {
            var now = rig.Clock.GetUtcNow();
            rig.Watch.Hear(new Notice.CantHear(now, AwakeRig.Both));
            rig.Watch.Hear(SensorsNow.Out);
            rig.Watch.Hear(new Notice.AnswersAgain(now, AwakeRig.Both));
            rig.Watch.Hear(new Notice.Movement(now.AddTicks(time), AwakeRig.Both));
            rig.Watch.Hear(then);
            await Task.Delay(TimeSpan.FromMilliseconds(2));
        }
    }
}
