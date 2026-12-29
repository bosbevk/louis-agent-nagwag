using System.Net;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking;

/// <summary>When the AI is woken while somebody comes, stays and goes. Each turn is paid for.</summary>
public sealed class VisitTests
{
    /// <summary>Somebody moves for an hour, and it looks all that time, with no count of an hour.</summary>
    [Test]
    public async Task SomebodyWhoMovesForAnHour_IsLookedAtAllThatTime()
    {
        await using var rig = new AwakeRig();
        for (var turn = 1; turn <= 60; turn++)
        {
            rig.MoveAfter(minutes: 1);
            await rig.UntilWokenAsync(turn);
        }

        Assert.That(rig.Told.Where(news => news.Why is not null), Is.Empty);
    }

    /// <summary>
    /// While the sensors notice something, the next look begins as soon as the one before has ended, with nothing
    /// more heard of them, and it stops when they notice nothing or the person asks for quiet.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task WhileTheSensorsNotice_TheNextLookBeginsAsTheLastEnds(bool quiet)
    {
        await using var rig = new AwakeRig();
        var room = new SemaphoreSlim(0);
        var hushed = false;
        rig.Model = async (_, stop) =>
        {
            await room.WaitAsync(stop);
            if (!Volatile.Read(ref hushed)) await rig.SayAsync("A man sits at the desk.");
        };
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        for (var turn = 1; turn <= 20; turn++)
        {
            await rig.UntilAsync(() => rig.Calls.Count == turn, $"Turn {turn}");
            rig.Clock.Advance(TimeSpan.FromSeconds(10));
            room.Release();
        }

        await rig.UntilAsync(() => rig.Calls.Count == 21, "The turn after");
        Volatile.Write(ref hushed, quiet);
        if (quiet) rig.Watch.SetQuiet(true);
        else rig.Watch.Hear(SensorsNow.Nothing);
        room.Release();
        // Sensors that went quiet have a short line of their own, which the log keeps after the turn's end.
        await rig.UntilAsync(() => rig.Log.Lines.Count >= 21, "The last turn's end");
        rig.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.That(rig.Calls, Has.Count.EqualTo(21));
    }

    /// <summary>
    /// The day has one brake. It warns once when most of it is used, says once that it stopped, and looks again once
    /// the 24 hours have room.
    /// </summary>
    [Test]
    public async Task AtTheDaysLimit_ItWarnsOnce_AndSaysOnceThatItStopped()
    {
        await using var rig = new AwakeRig(WakeLimits.Default with { DayDollars = 1 });
        rig.TurnCost = 0.3m;
        for (var turn = 1; turn <= 4; turn++)
        {
            rig.MoveAfter(minutes: 1);
            await rig.UntilWokenAsync(turn);
        }

        rig.MoveAfter(minutes: 1);
        await rig.UntilAsync(() => rig.Shown.Count == 1, "The sensors' line");
        rig.MoveAfter(minutes: 1);
        await rig.UntilAsync(() => rig.Shown.Count == 2, "The next one");
        var stopped = (rig.Calls.Count, string.Join(",", rig.Told.Select(news => news.Why).OfType<NoLook>()));
        rig.Clock.Advance(TimeSpan.FromHours(24));
        rig.Move();
        await rig.UntilAsync(() => rig.Calls.Count == 5, "A look the next day");

        Assert.That(stopped, Is.EqualTo((4, $"{NoLook.DayNearlyFull},{NoLook.DayFull}")));
    }

    /// <summary>
    /// With the credit used up it says so once, tries again now and then by itself, and says when it can look again.
    /// </summary>
    [Test]
    public async Task WithTheCreditUsedUp_ItSaysSoOnce_AndWhenItCanLookAgain()
    {
        await using var rig = new AwakeRig();
        var hasCredit = false;
        rig.Model = async (_, _) =>
        {
            if (!Volatile.Read(ref hasCredit))
                throw new HttpRequestException("no", null, HttpStatusCode.PaymentRequired);
            await rig.SayAsync("A man sits at the desk.");
        };
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        await TurnsAsync(2);
        Volatile.Write(ref hasCredit, true);
        await TurnsAsync(3);
        await rig.UntilAsync(() => rig.Told.Any(news => news.Said is not null), "What was seen");

        Assert.That(rig.Told.Take(3).Select(news => news.Why),
            Is.EqualTo(new NoLook?[] { NoLook.NoCredit, NoLook.CreditBack, null }));
        return;

        // The time goes by in small steps until the next try has come, however the threads fall.
        Task TurnsAsync(int turns) => rig.UntilAsync(() =>
        {
            if (rig.Calls.Count >= turns) return true;
            rig.Clock.Advance(TimeSpan.FromSeconds(5));
            return false;
        }, $"Turn {turns}");
    }

    /// <summary>
    /// Looks by themselves that fail after their photo was read are said once in the visit, not once a look.
    /// </summary>
    [Test]
    public async Task LooksThatKeepFailing_AreSaidOnce()
    {
        await using var rig = new AwakeRig();
        // It looks, its reader sees nobody, and it never ends its turn.
        rig.Model = (_, _) =>
        {
            rig.Turn.NoteSeen(EventPhotosRig.APhoto, new PictureReading([], [], PeopleSeen.None, false),
                CancellationToken.None);
            return Task.CompletedTask;
        };
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        await rig.UntilAsync(() =>
        {
            if (rig.Calls.Count >= 4) return true;
            rig.Clock.Advance(TimeSpan.FromSeconds(5));
            return false;
        }, "Four turns");

        Assert.That(rig.Told.Count(news => news.Why == NoLook.AiFailed), Is.EqualTo(1));
    }

    /// <summary>
    /// Looks back to back never run into an answer the person waits for: none begins while they are busy, and one
    /// does as soon as they are free. A look that finds nothing new tells nothing and keeps no photo, so the photo
    /// they were offered stays the newest.
    /// </summary>
    [Test]
    public async Task LooksBackToBack_LeaveThePersonTheirTurn_AndTheirPhoto()
    {
        await using var rig = new AwakeRig();
        var room = new SemaphoreSlim(0);
        var free = new TaskCompletionSource<bool>();
        rig.Model = async (call, stop) =>
        {
            await room.WaitAsync(stop);
            if (call.IsNewVisit) await rig.SayAsync("A man sits at the desk.");
            else await rig.SayAsync("", Finding.NothingNew);
        };
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        await rig.UntilAsync(() => rig.Calls.Count == 1, "The first turn");
        rig.Person = _ => free.Task;
        room.Release();
        await rig.UntilAsync(() => rig.Log.Lines.Count == 1, "The first turn's end");
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        var whileBusy = rig.Calls.Count;
        rig.Person = _ => Task.FromResult(true);
        free.SetResult(true);
        await rig.UntilAsync(() => rig.Calls.Count == 2, "A look once they are free");
        room.Release();
        await rig.UntilAsync(() => rig.Calls.Count == 3, "The one after");

        Assert.That((whileBusy, rig.Told.Count, rig.Offered.Count, rig.Shown.Count), Is.EqualTo((1, 1, 1, 0)));
    }

    /// <summary>What moves while a turn runs waits, and the next turn is told of all of it.</summary>
    [Test]
    public async Task MovementsBeforeTheNextTurn_AreToldInOne()
    {
        await using var rig = new AwakeRig();
        var room = new SemaphoreSlim(0);
        rig.Model = async (_, stop) =>
        {
            await room.WaitAsync(stop);
            await rig.SayAsync("A man sits at the desk.");
        };
        rig.Move();
        await rig.UntilAsync(() => rig.Calls.Count == 1, "The first turn");
        var early = rig.MoveAfterSeconds(5);
        var later = rig.MoveAfterSeconds(5);
        room.Release(2);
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

    /// <summary>Somebody who stays is looked at again, with a new photo in the same event.</summary>
    [Test]
    public async Task WhoStays_GetsANewPhoto_InTheSameEvent()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilToldAsync(1);
        rig.Clock.Advance(TimeSpan.FromMinutes(2));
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
        rig.Clock.Advance(TimeSpan.FromMinutes(2));
        rig.Move(heard);
        await rig.UntilWokenAsync(2);
        rig.Clock.Advance(TimeSpan.FromMinutes(5));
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
        rig.Clock.Advance(TimeSpan.FromMinutes(2));
        var later = rig.Move(NoticingSensors.Radar);
        await rig.UntilWokenAsync(2);

        Assert.That(rig.Calls[1].Moved, Is.EqualTo(new[] { new Moved(later, NoticingSensors.Radar) }));
    }
}
