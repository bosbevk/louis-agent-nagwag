using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking;

/// <summary>When the AI is woken while somebody comes, stays and goes. Each turn is paid for.</summary>
public sealed class VisitTests
{
    /// <summary>
    /// One long visit is looked at after 0, 2, 7 and so on to 37 minutes. Then its nine turns are used, which the
    /// person hears once, and somebody new within the same hour still gets a turn.
    /// </summary>
    [Test]
    public async Task ALongVisit_GetsNineTurns_AndANewOneStillGetsItsOwn()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);
        rig.MoveAfter(minutes: 2);
        await rig.UntilWokenAsync(2);
        for (var turn = 3; turn <= 9; turn++)
        {
            rig.MoveAfter(minutes: 5);
            await rig.UntilWokenAsync(turn);
        }

        rig.MoveAfter(minutes: 5);
        await rig.UntilAsync(() => rig.Told.Any(news => news.Why == NoLook.HourFull), "The full hour");
        rig.MoveAfter(minutes: 10);
        await rig.UntilWokenAsync(10);

        var starts = rig.Calls.Select(call => (call.Moved[0].At - EventPhotosRig.Began).TotalMinutes);
        Assert.Multiple(() =>
        {
            Assert.That(starts, Is.EqualTo(new[] { 0, 2, 7, 12, 17, 22, 27, 32, 37, 52 }));
            Assert.That(rig.Calls.Select(call => call.IsNewVisit), Is.EqualTo(
                new[] { true, false, false, false, false, false, false, false, false, true }));
            // Once, with when there is room again: an hour after the first turn.
            Assert.That(rig.Told.Where(news => news.Why == NoLook.HourFull).Select(news => news.LooksAgainAt),
                Is.EqualTo(new DateTimeOffset?[] { EventPhotosRig.Began.AddHours(1) }));
        });
    }

    /// <summary>Whatever visits come, the hour's thirteenth turn never does.</summary>
    [Test]
    public async Task TheThirteenthTurnOfAnHour_NeverComes()
    {
        var limits = WakeLimits.Default with { VisitOverAfter = TimeSpan.FromMinutes(2) };
        await using var rig = new AwakeRig(limits);
        for (var visit = 1; visit <= 12; visit++)
        {
            rig.MoveAfter(minutes: 3);
            await rig.UntilWokenAsync(visit);
        }

        rig.MoveAfter(minutes: 3);
        await rig.UntilAsync(() => rig.Told.Any(news => news.Why == NoLook.HourFull), "The full hour");

        Assert.That(rig.Calls, Has.Count.EqualTo(12));
    }

    /// <summary>What moves before the next turn is due waits, and that turn is told of all of it.</summary>
    [Test]
    public async Task MovementsBeforeTheNextTurn_AreToldInOne()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);

        var early = rig.MoveAfter(minutes: 1);
        rig.Clock.Advance(TimeSpan.FromSeconds(30));
        var later = rig.Move();
        // Only now is the turn due, so both were there before it however the threads fall.
        rig.Clock.Advance(TimeSpan.FromSeconds(30));
        await rig.UntilWokenAsync(2);

        Assert.That(rig.Calls[1].Moved.Select(moved => moved.At), Is.EqualTo(new[] { early, later }));
    }

    /// <summary>A later turn knows what the person was last told, so it can speak only of what changed.</summary>
    [Test]
    public async Task ALaterTurn_KnowsWhatWasSaidLast()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);
        rig.MoveAfter(minutes: 2);
        await rig.UntilWokenAsync(2);

        Assert.That(rig.Calls.Select(call => call.Before),
            Is.EqualTo(new[] { null, new ToldBefore(EventPhotosRig.Began, "A man sits at the desk.") }));
    }

    /// <summary>
    /// Whoever was told of and sits on is no line on the screen, however often they move, but the log has each look.
    /// </summary>
    [Test]
    public async Task WhoWasToldOfAndSitsOn_IsToldOfOnce()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);
        rig.FindNothingNew(PeopleSeen.One);
        rig.MoveAfter(minutes: 2);
        await rig.UntilWokenAsync(2);
        rig.MoveAfter(minutes: 5);
        await rig.UntilWokenAsync(3);

        Assert.That((rig.Told.Count, rig.Shown.Count, rig.Offered.Count, rig.Log.Lines[^1].Text), Is.EqualTo((1, 0, 1,
            "The AI was woken for the movement of 2027-01-10T18:07:00.000Z: nothing new.")));
    }

    /// <summary>
    /// Somebody who sits there and moves right after a look is looked at again so early that the turn is over before
    /// the line has to be shown.
    /// </summary>
    [Test]
    public async Task WhoMovesRightAfterALook_IsLookedAtBeforeTheLineIsDue()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);
        rig.FindNothingNew(PeopleSeen.One);
        rig.MoveAfter(minutes: 2);
        await rig.UntilWokenAsync(2);
        rig.MoveAfterSeconds(10);
        await rig.UntilAsync(() => rig.Clock.CountSet(TimeSpan.FromMinutes(4)) > 0, "The wait for the next look");
        rig.Clock.Advance(TimeSpan.FromMinutes(4));
        await rig.UntilWokenAsync(3);
        rig.Clock.Advance(TimeSpan.FromMinutes(2));

        Assert.That((rig.Told.Count, rig.Shown.Count), Is.EqualTo((1, 0)));
    }

    /// <summary>
    /// Somebody who was there before the chat opened is looked at once they move, in the event the Eye has had since
    /// then, or in none at all.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task WhoWasThereBeforeTheChat_IsLookedAt(bool hasEvent)
    {
        var there = hasEvent ? EventPhotosRig.AnEvent() : null;
        await using var rig =
            new AwakeRig(opening: EventPhotosRig.HealthWith(EventPhotosRig.Pretend.Health!.PretendParts, there));
        rig.MoveWithNoNewEvent();
        await rig.UntilToldAsync(1);

        Assert.That((rig.Told[0].Said, rig.Told[0].Why), Is.EqualTo(("A man sits at the desk.", (NoLook?)null)));
    }

    /// <summary>Somebody who stays is looked at again after two minutes, with a new photo in the same event.</summary>
    [Test]
    public async Task WhoStays_GetsANewPhoto_InTheSameEvent()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilToldAsync(1);
        rig.Clock.Advance(rig.Limits.LookAgainAfter);
        rig.MoveWithNoNewEvent();
        await rig.UntilToldAsync(2);

        Assert.That((rig.Told[1].Why, rig.Offered.Count), Is.EqualTo(((NoLook?)null, 2)));
    }

    /// <summary>With the other sensor known to be broken one alone wakes the AI, which is told of both.</summary>
    [TestCase(NoticingSensors.MotionSensor, NoticingSensors.Radar)]
    [TestCase(NoticingSensors.Radar, NoticingSensors.MotionSensor)]
    public async Task OneSensorAlone_WakesIt_WhenTheOtherIsBroken(NoticingSensors heard, NoticingSensors broken)
    {
        await using var rig = new AwakeRig();
        rig.Watch.Hear(new Notice.CantHear(EventPhotosRig.Began, broken));
        rig.Move(heard);
        await rig.UntilWokenAsync(1);

        Assert.That((rig.Calls[0].Moved.Single().By, rig.Calls[0].Lost), Is.EqualTo((heard, broken)));
    }

    /// <summary>
    /// With both heard, either alone begins a visit and keeps it going, for minutes on end, and the AI is told which.
    /// </summary>
    [TestCase(NoticingSensors.Radar)]
    [TestCase(NoticingSensors.MotionSensor)]
    public async Task EitherSensorAlone_BeginsAVisit_AndKeepsItGoing(NoticingSensors heard)
    {
        await using var rig = new AwakeRig();
        rig.Move(heard);
        await rig.UntilWokenAsync(1);
        rig.Clock.Advance(rig.Limits.LookAgainAfter);
        rig.Move(heard);
        await rig.UntilWokenAsync(2);
        rig.Clock.Advance(rig.Limits.ThenEvery);
        rig.Move(heard);
        await rig.UntilWokenAsync(3);

        Assert.That(rig.Calls.Select(call => (call.Moved.Single().By, call.IsNewVisit, call.Lost)), Is.EqualTo(new[]
        {
            (heard, true, NoticingSensors.None),
            (heard, false, NoticingSensors.None),
            (heard, false, NoticingSensors.None)
        }));
    }

    /// <summary>The other sensor joining a movement the AI was told of already asks no further turn.</summary>
    [Test]
    public async Task TheOtherSensorJoiningAMovementItLookedAt_AsksNoNewTurn()
    {
        await using var rig = new AwakeRig();
        var began = rig.Move(NoticingSensors.Radar);
        await rig.UntilWokenAsync(1);
        rig.Watch.Hear(new Notice.Joined(began, NoticingSensors.MotionSensor));
        rig.Clock.Advance(rig.Limits.LookAgainAfter);
        var later = rig.Move(NoticingSensors.Radar);
        await rig.UntilWokenAsync(2);

        Assert.That(rig.Calls[1].Moved, Is.EqualTo(new[] { new Moved(later, NoticingSensors.Radar) }));
    }
}
