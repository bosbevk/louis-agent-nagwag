using System.Net;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Signs;

/// <summary>
/// While the sensors fire and look after look fails, the person hears now and then that it still can't see, and never
/// once it has stopped, in quiet or after a look that worked.
/// </summary>
public sealed class CannotSeeTests
{
    private static readonly TimeSpan Rest = TimeSpan.FromSeconds(10);

    /// <summary>A turn may take longer than the rest of a used-up credit, so their waits can be told apart.</summary>
    private static readonly WakeLimits Limits =
        WakeLimits.Default with { NextLookAfter = Rest, TurnTime = TimeSpan.FromSeconds(90) };

    /// <summary>The reason is said at once, and the short line at most once a minute after it.</summary>
    [Test]
    public async Task LooksThatGoOnFailing_AreSaidOnceAMinute()
    {
        await using var rig = await FailingAsync(Limits);
        var seen = new List<int>();
        foreach (var look in new[] { 6, 7, 12, 13 })
        {
            await LookUntilAsync(rig, look);
            seen.Add(CannotSee(rig));
        }

        Assert.Multiple(() =>
        {
            Assert.That(seen, Is.EqualTo(new[] { 0, 1, 1, 2 }));
            Assert.That(rig.Told.Select(news => news.Why), Is.EqualTo(new NoLook?[] { NoLook.AiFailed }));
        });
    }

    /// <summary>A person may have the short line come sooner.</summary>
    [Test]
    public async Task TheTimeBetweenThem_IsThePersons()
    {
        await using var rig = await FailingAsync(Limits with { StillTryingEvery = TimeSpan.FromSeconds(30) });
        var seen = new List<int>();
        foreach (var look in new[] { 3, 4, 7 })
        {
            await LookUntilAsync(rig, look);
            seen.Add(CannotSee(rig));
        }

        Assert.That(seen, Is.EqualTo(new[] { 0, 1, 2 }));
    }

    /// <summary>Once a look works, nothing says it still can't see.</summary>
    [Test]
    public async Task ALookThatWorked_EndsIt()
    {
        await using var rig = await FailingAsync(Limits);
        await LookUntilAsync(rig, 7);

        rig.FindNothingNew(PeopleSeen.None);
        await LookUntilAsync(rig, 20);

        Assert.That(CannotSee(rig), Is.EqualTo(1));
    }

    /// <summary>Quiet silences it.</summary>
    [Test]
    public async Task Quiet_SilencesIt()
    {
        await using var rig = await FailingAsync(Limits);
        await LookUntilAsync(rig, 7);

        rig.Watch.SetQuiet(true);
        rig.Clock.Advance(TimeSpan.FromMinutes(3));

        Assert.That(CannotSee(rig), Is.EqualTo(1));
    }

    /// <summary>With the day's most used up it has stopped, and never says that it tries, whatever moves.</summary>
    [TestCase(100, 1)]
    [TestCase(7, 0)]
    public async Task OnceTheDaysMostIsUsedUp_ItNeverSaysItTries(int dayLooks, int lines)
    {
        // Only the turns of a model with no price are counted against the day's looks.
        const int turns = 7;
        var dayIsFull = dayLooks == turns;
        // Give the daily rest a distinct length from the other timers in this rig.
        var limits = Limits with { DayLooks = dayLooks, VisitOverAfter = TimeSpan.FromMinutes(12) };
        await using var rig = await FailingAsync(limits, turnCost: null);
        await LookUntilAsync(rig, turns - 1);
        rig.Clock.Advance(Rest);
        await rig.UntilWokenAsync(turns);
        var nextWait = dayIsFull ? limits.VisitOverAfter / 2 : Rest;
        await UntilSetAsync(rig, nextWait, dayIsFull ? 1 : turns);
        var waits = rig.Clock.CountSet(nextWait);

        // The pending retry can run as the clock advances, so publish its health first.
        rig.Health = HealthRead.Unread(new TimeoutException());
        rig.Clock.Advance(TimeSpan.FromMinutes(2));
        if (dayIsFull) rig.MoveWithNoNewEvent();
        await rig.UntilAsync(() => rig.Told.Any(news => news.Why is NoLook.EyeAway), "Unread Eye health");
        await UntilSetAsync(rig, nextWait, waits + 1);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Calls, Has.Count.EqualTo(turns));
            Assert.That(rig.Costs, Has.Count.EqualTo(turns));
            Assert.That(rig.Told.Count(news => news.Why is NoLook.DayFull), Is.EqualTo(dayIsFull ? 1 : 0));
            Assert.That(CannotSee(rig), Is.EqualTo(lines));
        });
    }

    /// <summary>While the credit is used up it has stopped, though the Eye fails too meanwhile.</summary>
    [TestCase(HttpStatusCode.BadRequest, 10, 14, 2)]
    [TestCase(HttpStatusCode.PaymentRequired, 60, 4, 0)]
    public async Task WhileTheCreditIsUsedUp_ItNeverSaysItTries(HttpStatusCode refusal, int rest, int looks,
        int lines)
    {
        await using var rig = new AwakeRig(Limits);
        rig.Model = (_, _) => throw new HttpRequestException("no", null, refusal);
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        var wait = TimeSpan.FromSeconds(rest);
        await UntilSetAsync(rig, wait, 1);

        rig.Health = HealthRead.Unread(new TimeoutException());
        for (var look = 2; look <= looks; look++)
        {
            rig.Clock.Advance(wait);
            await UntilSetAsync(rig, wait, look);
        }

        Assert.That(CannotSee(rig), Is.EqualTo(lines));
    }

    private static int CannotSee(AwakeRig rig) => rig.Signs.Count(sign => sign.Kind is SignKind.StillCannotSee);

    /// <summary>Sensors that notice something, and a first look that fails.</summary>
    private static async Task<AwakeRig> FailingAsync(WakeLimits limits, decimal? turnCost = 0m)
    {
        var rig = new AwakeRig(limits)
        {
            Model = (_, _) => throw new InvalidOperationException(), TurnCost = turnCost
        };
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        await UntilSetAsync(rig, Rest, 1);
        return rig;
    }

    /// <summary>One look after the other, until there were this many.</summary>
    private static async Task LookUntilAsync(AwakeRig rig, int looks)
    {
        for (var look = rig.Calls.Count + 1; look <= looks; look++)
        {
            rig.Clock.Advance(Rest);
            await UntilSetAsync(rig, Rest, look);
        }
    }

    /// <summary>Waits until this many looks have ended and set the wait for the next one.</summary>
    private static Task UntilSetAsync(AwakeRig rig, TimeSpan wait, int looks) =>
        rig.UntilAsync(() => rig.Clock.CountSet(wait) >= looks, $"The wait after look {looks}");
}
