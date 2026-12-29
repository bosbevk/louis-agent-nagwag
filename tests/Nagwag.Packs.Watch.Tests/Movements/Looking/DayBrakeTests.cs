using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Testing.Clocks;

namespace Nagwag.Packs.Watch.Tests.Movements.Looking;

/// <summary>What the day's brake counts of turns whose cost isn't wholly known.</summary>
public sealed class DayBrakeTests
{
    private const decimal MostOfATurn = 0.1m;

    private readonly DeadlineClock _clock = new(EventPhotosRig.Began);

    /// <summary>
    /// What is known always counts, and a request that was cut off counts as the most a turn may cost. So 0.15 dollars
    /// and one such request a turn come to a dollar with the fourth.
    /// </summary>
    [Test]
    public void ARequestThatWasCutOff_NeverHidesTheKnownDollars()
    {
        var brake = Brake();
        for (var turn = 1; turn <= 3; turn++) brake.Note(new KeptCost(new TurnSpent(0.15m, 1)), Task.CompletedTask);
        var before = brake.IsReached;
        brake.Note(new KeptCost(new TurnSpent(0.15m, 1)), Task.CompletedTask);

        Assert.That((before, brake.IsReached), Is.EqualTo((false, true)));
    }

    /// <summary>A model with no price goes by its looks, whatever became of its requests.</summary>
    [Test]
    public void AModelWithNoPrice_StaysOnTheCountOfLooks()
    {
        var brake = Brake();
        for (var turn = 1; turn <= 19; turn++) brake.Note(new KeptCost(Unpriced), Task.CompletedTask);
        var before = brake.IsReached;
        brake.Note(new KeptCost(Unpriced), Task.CompletedTask);

        Assert.That((before, brake.IsReached), Is.EqualTo((false, true)));
    }

    /// <summary>
    /// A turn that hangs counts as the most one may cost until it ends, and then as what it cost, also when that is
    /// known only later.
    /// </summary>
    [Test]
    public void ATurnThatHangs_CountsAsTheMost_UntilItEnds()
    {
        var brake = Brake();
        var ends = new TaskCompletionSource();
        var cost = new KeptCost(new TurnSpent(0));
        for (var turn = 1; turn <= 10; turn++) brake.Note(cost, ends.Task);
        var whileItHangs = brake.IsReached;
        ends.SetResult();
        var onceEnded = brake.IsReached;
        cost.Spent = new TurnSpent(MostOfATurn);

        Assert.That((whileItHangs, onceEnded, brake.IsReached), Is.EqualTo((true, false, true)));
    }

    /// <summary>There is room again once enough of the oldest turns are a day old.</summary>
    [Test]
    public void ThereIsRoom_OnceEnoughOfTheOldestTurnsAreADayOld()
    {
        var brake = Brake();
        for (var turn = 1; turn <= 4; turn++)
        {
            brake.Note(new KeptCost(new TurnSpent(0.4m)), Task.CompletedTask);
            _clock.Advance(TimeSpan.FromHours(1));
        }

        // It is at 1.6 dollars, so the first two have to go, and the second of them is three hours old.
        var wait = brake.UntilRoom();
        _clock.Advance(TimeSpan.FromHours(21) - TimeSpan.FromSeconds(1));
        var before = brake.IsReached;
        _clock.Advance(TimeSpan.FromSeconds(1));

        Assert.That((wait, before, brake.IsReached), Is.EqualTo((TimeSpan.FromHours(21), true, false)));
    }

    /// <summary>A turn of a model with no price, which had requests cut off as well.</summary>
    private static TurnSpent Unpriced { get; } = new(0, 5, HasPrice: false);

    /// <summary>A day of one dollar or twenty looks.</summary>
    private DayBrake Brake() => new(1, 20, MostOfATurn, _clock);
}
