using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;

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
            Assert.That(rig.Told.Count(news => news.Why == NoLook.HourFull), Is.EqualTo(1));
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
        var due = rig.MoveAfter(minutes: 1);
        await rig.UntilWokenAsync(2);

        Assert.That(rig.Calls[1].Moved.Select(moved => moved.At), Is.EqualTo(new[] { early, due }));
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

    /// <summary>Nothing worth telling is no line on the screen, but the log has it.</summary>
    [Test]
    public async Task NothingNew_IsSaidToNobody()
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, _) => rig.SayAsync("", Finding.NothingNew);
        rig.Move();
        await rig.UntilWokenAsync(1);

        Assert.That((rig.Told.Count, rig.Offered.Last, rig.Log.Lines.Single().Text), Is.EqualTo((0, (object?)null,
            "The AI was woken for the movement of 2027-01-10T18:00:00.000Z: nothing new.")));
    }

    /// <summary>
    /// The Eye gives one photo for each event it opens, so somebody who stays gets no second. That is told once, wakes
    /// nobody, and uses none of the hour's turns.
    /// </summary>
    [Test]
    public async Task ARefusedLaterLook_IsToldOnce_AndWakesNobody()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilWokenAsync(1);
        for (var look = 1; look <= 2; look++)
        {
            rig.Clock.Advance(TimeSpan.FromMinutes(5));
            rig.MoveWithNoNewEvent();
            for (var pause = 1; pause <= 3; pause++)
            {
                await rig.UntilAsync(
                    () => rig.Clock.CountSet(rig.Limits.Photo.LookEvery) >= (look - 1) * 3 + pause, "A pause");
                rig.Clock.Advance(rig.Limits.Photo.LookEvery);
            }

            await rig.UntilAsync(() => rig.Log.Lines.Count == 1 + look, "The refusal's line in the log");
        }

        Assert.That((rig.Calls.Count, string.Join(",", rig.Told.Select(news => news.Why))),
            Is.EqualTo((1, $",{NoLook.UsedEvent}")));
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

    /// <summary>While both can be heard one alone wakes nobody, and the other joining it does.</summary>
    [Test]
    public async Task WhileBothAreHeard_TheSecondSensorWakesIt()
    {
        await using var rig = new AwakeRig();
        rig.MoveAfter(minutes: 0);
        await rig.UntilWokenAsync(1);
        rig.Clock.Advance(TimeSpan.FromMinutes(20));
        var alone = rig.Move(NoticingSensors.Radar);
        rig.Clock.Advance(TimeSpan.FromMinutes(1));
        var began = rig.Move(NoticingSensors.Radar);
        rig.Watch.Hear(new Notice.Joined(began, NoticingSensors.MotionSensor));
        await rig.UntilWokenAsync(2);

        Assert.That(rig.Calls[1].Moved, Is.EqualTo(new[] { new Moved(began, AwakeRig.Both) }), $"and not {alone}");
    }
}
