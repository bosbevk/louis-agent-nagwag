using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Tests.Noticing;

namespace Nagwag.Packs.Watch.Tests.Movements.Looking;

/// <summary>How many looks an hour holds. Each look is paid for, so every edge of the count is held.</summary>
public sealed class LooksInAnHourTests
{
    /// <summary>When every test begins.</summary>
    private static readonly DateTimeOffset Began = new(2027, 1, 10, 18, 0, 0, TimeSpan.Zero);

    /// <summary>With the program's own limits the twelfth look is taken and the thirteenth isn't.</summary>
    [Test]
    public void TheDefaultHour_HoldsTwelveLooks_AndNoThirteenth()
    {
        var looks = new LooksInAnHour(LookLimits.Default, new ListeningClock(Began));

        var taken = Enumerable.Range(1, 13).Select(_ => looks.TryTake(newVisit: true)).ToList();

        Assert.That(taken, Is.EqualTo(Enumerable.Repeat(true, 12).Append(false)));
    }

    /// <summary>
    /// Each look is free again 60 minutes after it was taken and not a tick before, and one refused meanwhile counts
    /// for nothing.
    /// </summary>
    [Test]
    public void ALookIsFreeAgain_SixtyMinutesAfterItWasTaken_AndNoSooner()
    {
        var clock = new ListeningClock(Began);
        var looks = new LooksInAnHour(LookLimits.Default with { MostAnHour = 2 }, clock);
        var first = looks.TryTake(newVisit: true);
        clock.Advance(TimeSpan.FromMinutes(10));
        var second = looks.TryTake(newVisit: true);

        clock.Advance(TimeSpan.FromMinutes(50) - TimeSpan.FromTicks(1));
        var justBefore = looks.TryTake(newVisit: true);
        clock.Advance(TimeSpan.FromTicks(1));
        var onTheHour = looks.TryTake(newVisit: true);
        var rightAfter = looks.TryTake(newVisit: true);

        Assert.That((first, second, justBefore, onTheHour, rightAfter),
            Is.EqualTo((true, true, false, true, false)));
    }

    /// <summary>Setting the computer's clock on or back frees no look and holds none back.</summary>
    [TestCase(2)]
    [TestCase(-2)]
    public void SettingTheWallClock_ChangesNothing(int hours)
    {
        var clock = new ListeningClock(Began);
        var looks = new LooksInAnHour(LookLimits.Default with { MostAnHour = 1 }, clock);
        var first = looks.TryTake(newVisit: true);

        clock.Jump(TimeSpan.FromHours(hours));
        var afterTheJump = looks.TryTake(newVisit: true);
        clock.Advance(TimeSpan.FromMinutes(60));
        var anHourLater = looks.TryTake(newVisit: true);

        Assert.That((first, afterTheJump, anHourLater), Is.EqualTo((true, false, true)));
    }

    /// <summary>
    /// A visit that goes on leaves the kept looks to new ones, and is told how long it is until it may look again.
    /// </summary>
    [Test]
    public void AVisitThatGoesOn_LeavesTheKeptLooks_AndKnowsWhenItIsNext()
    {
        var clock = new ListeningClock(Began);
        var looks = new LooksInAnHour(new LookLimits(MostAnHour: 3, KeptForNewVisits: 1), clock);
        looks.TryTake(newVisit: true);
        clock.Advance(TimeSpan.FromMinutes(10));
        looks.TryTake(newVisit: false);

        Assert.That((looks.TryTake(newVisit: false), looks.UntilFree(newVisit: false), looks.UntilFree(newVisit: true)),
            Is.EqualTo((false, TimeSpan.FromMinutes(50), TimeSpan.Zero)));
    }
}
