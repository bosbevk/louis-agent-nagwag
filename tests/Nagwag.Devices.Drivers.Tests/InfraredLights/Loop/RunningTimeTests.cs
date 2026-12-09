using Nagwag.Devices.Drivers.InfraredLights.Loop;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Loop;

/// <summary>
/// Running time counts only what the loop saw, so a gap it slept through, or a clock set back, never ages a trip out
/// of its window sooner.
/// </summary>
public sealed class RunningTimeTests
{
    private static readonly TimeSpan Period = TimeSpan.FromSeconds(1);

    /// <summary>A pass on time adds the time since the last one.</summary>
    [Test]
    public void APassOnTime_AddsTheTimeSinceTheLast() =>
        Assert.That(new RunningTime().After(TimeSpan.FromMilliseconds(800), Period).Total,
            Is.EqualTo(TimeSpan.FromMilliseconds(800)));

    /// <summary>A pass after a long gap adds one period, never the gap.</summary>
    [Test]
    public void APassAfterALongGap_AddsOnlyOnePeriod() =>
        Assert.That(new RunningTime().After(TimeSpan.FromHours(30), Period).Total, Is.EqualTo(Period));

    /// <summary>A clock that went back adds nothing.</summary>
    [Test]
    public void AClockThatWentBack_AddsNothing() =>
        Assert.That(new RunningTime().After(TimeSpan.FromSeconds(-5), Period).Total, Is.EqualTo(TimeSpan.Zero));

    /// <summary>
    /// Too little running time keeps a trip in the window longer, never shorter: a day of wall clock with the loop
    /// asleep still holds it.
    /// </summary>
    [Test]
    public void TooLittleRunningTime_KeepsATripInTheWindow()
    {
        var window = TimeSpan.FromHours(24);
        var trip = new RunningTime(TimeSpan.FromMinutes(10));

        var afterADayAsleep = trip.After(TimeSpan.FromHours(24), Period);
        var afterAFullDayRunning = new RunningTime(trip.Total + window);

        Assert.Multiple(() =>
        {
            Assert.That(afterADayAsleep.Holds(trip, window), Is.True);
            Assert.That(afterAFullDayRunning.Holds(trip, window), Is.False);
        });
    }
}
