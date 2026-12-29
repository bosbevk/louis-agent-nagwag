using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Money;

/// <summary>What the person hears at the day's limit, and what a turn counts that didn't end by itself.</summary>
public sealed class DayLimitTests
{
    /// <summary>
    /// Somebody stays and nothing new moves. The person hears once that it stopped, and it looks again once the 24
    /// hours have room.
    /// </summary>
    [Test]
    public async Task WhileSomebodyStays_ItSaysOnceThatItStopped_AndLooksAgainOnceThereIsRoom()
    {
        await using var rig = new AwakeRig(WakeLimits.Default with { DayDollars = 1 });
        rig.TurnCost = 0.3m;
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        await rig.UntilAsync(() => rig.Told.Any(news => news.Why == NoLook.DayFull), "That it stopped");
        var stoppedAfter = rig.Calls.Count;
        await rig.UntilAsync(() =>
        {
            if (rig.Calls.Count > stoppedAfter) return true;
            rig.Clock.Advance(TimeSpan.FromMinutes(5));
            return false;
        }, "A look the next day");
        var waited = rig.Clock.GetUtcNow() - EventPhotosRig.Began;

        Assert.Multiple(() =>
        {
            Assert.That(stoppedAfter, Is.EqualTo(4));
            Assert.That(rig.Told.Count(news => news.Why == NoLook.DayFull), Is.EqualTo(1));
            Assert.That(waited, Is.GreaterThanOrEqualTo(TimeSpan.FromHours(24)));
        });
    }

    /// <summary>The look that reaches the limit is the last for now, so nothing says it is still looking.</summary>
    [Test]
    public async Task TheLookThatReachesTheLimit_NeverSaysItIsStillLooking()
    {
        await using var rig = new AwakeRig(WakeLimits.Default with { DayDollars = 1 });
        rig.TurnCost = 2;
        rig.FindNothingNew(PeopleSeen.None);
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        await rig.UntilAsync(() => rig.Told.Any(news => news.Why == NoLook.DayFull), "That it stopped");

        Assert.That(rig.Signs, Is.Empty);
    }

    /// <summary>In quiet nothing is said of the limit, and once quiet is over it is.</summary>
    [Test]
    public async Task ALimitReachedInQuiet_IsSaidOnceQuietIsOver()
    {
        await using var rig = new AwakeRig(WakeLimits.Default with { DayDollars = 1 });
        rig.TurnCost = 2;
        rig.Model = (_, stop) => Task.Delay(Timeout.Infinite, stop);
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        await rig.UntilAsync(() => rig.Calls.Count == 1, "The turn");
        rig.Watch.SetQuiet(true);
        await rig.UntilAsync(() => rig.Log.Lines.Count == 1, "Its end");
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        var inQuiet = rig.Told.Count;
        rig.Watch.SetQuiet(false);
        await rig.UntilToldAsync(1);

        Assert.That((inQuiet, rig.Told[0].Why, rig.Calls.Count), Is.EqualTo((0, (NoLook?)NoLook.DayFull, 1)));
    }

    /// <summary>
    /// A turn that is cut off at its minute counts with its own cost, which is known only as it ends, and never with
    /// the cost of the one before.
    /// </summary>
    [Test]
    public async Task ATurnCutOffAtItsMinute_CountsWithItsOwnCost()
    {
        await using var rig = new AwakeRig(WakeLimits.Default with { DayDollars = 1 });
        rig.Model = async (_, stop) =>
        {
            try
            {
                await Task.Delay(Timeout.Infinite, stop);
            }
            finally
            {
                // Late, as a request's cost is written once it was broken off.
                await Task.Delay(TimeSpan.FromMilliseconds(50), CancellationToken.None);
                rig.Costs[0].Spent = new TurnSpent(5);
            }
        };
        rig.Move();
        await rig.UntilAsync(() => rig.Calls.Count == 1, "The turn");
        rig.Clock.Advance(rig.Limits.TurnTime);
        await rig.UntilToldAsync(1);
        await rig.UntilAsync(() => rig.Costs[0].Spent.Dollars > 0, "What the turn cost");
        rig.MoveAfterSeconds(20);
        await rig.UntilAsync(() => rig.Shown.Count == 2 || rig.Calls.Count == 2, "What comes of the next movement");
        await rig.UntilAsync(() => rig.Told.Count == 2 || rig.Calls.Count == 2, "What is told of it");

        Assert.That((rig.Calls.Count, rig.Told[^1].Why), Is.EqualTo((1, (NoLook?)NoLook.DayFull)));
    }

    /// <summary>Turns that take no notice of their end are never free: each counts as the most one may cost.</summary>
    [Test]
    public async Task TurnsThatNeverEnd_ReachTheLimit()
    {
        await using var rig = new AwakeRig(WakeLimits.Default with { DayDollars = 1, TurnDollars = 0.5m });
        rig.Model = (_, _) => new TaskCompletionSource().Task;
        for (var turn = 1; turn <= 2; turn++)
        {
            rig.MoveAfterSeconds(20);
            await rig.UntilAsync(() => rig.Calls.Count == turn, $"Turn {turn}");
            rig.Clock.Advance(rig.Limits.TurnTime);
            // A fault and why nobody looked, each time.
            await rig.UntilAsync(() => rig.Log.Lines.Count == 2 * turn, $"The end of turn {turn}");
        }

        rig.MoveAfterSeconds(20);
        await rig.UntilAsync(() => rig.Calls.Count == 3 || rig.Told.Any(news => news.Why == NoLook.DayFull),
            "What comes of the third movement");

        Assert.That(rig.Calls, Has.Count.EqualTo(2));
    }
}
