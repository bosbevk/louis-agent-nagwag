using Nagwag.Devices.Drivers.InfraredLights.Hardware;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Hardware;

/// <summary>Limits that don't hold together are refused, naming the one that doesn't.</summary>
public sealed class LightsLimitsTests
{
    /// <summary>A clearing temperature at or above the trip could never clear it.</summary>
    [Test]
    public void AClearingAtTheTrip_IsRefused() =>
        Assert.That(() => Limits(clearingCelsius: 70),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("clearingCelsius"));

    /// <summary>
    /// A stale age no longer than a period and a read's deadline would call a pass that is on time stale.
    /// </summary>
    [Test]
    public void AStaleAgeTooShort_IsRefused() =>
        Assert.That(() => Limits(staleAge: TimeSpan.FromSeconds(3)),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("staleAge"));

    /// <summary>No trip count below one, and no current limit at or below zero.</summary>
    [Test]
    public void ATripCountOfZero_AndNoCurrent_AreRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Limits(tripsToLockout: 0),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("tripsToLockout"));
            Assert.That(() => Limits(currentLimitAmps: 0),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("currentLimitAmps"));
        });

    /// <summary>
    /// A dark current of nothing, or one up at the current limit, couldn't tell a lit output from a dark one.
    /// </summary>
    [Test]
    public void ADarkCurrentOfZero_OrAtTheLimit_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Limits(darkCurrentAmps: 0),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("darkCurrentAmps"));
            Assert.That(() => Limits(darkCurrentAmps: 1),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("darkCurrentAmps"));
        });

    /// <summary>A switch with no time at all, or less, could never answer, while any time at all is kept.</summary>
    [Test]
    public void ASwitchDeadlineAtOrBelowZero_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Limits(switchDeadline: TimeSpan.Zero),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("switchDeadline"));
            Assert.That(() => Limits(switchDeadline: TimeSpan.FromSeconds(-1)),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("switchDeadline"));
            Assert.That(Limits(switchDeadline: TimeSpan.FromMilliseconds(1)).SwitchDeadline,
                Is.EqualTo(TimeSpan.FromMilliseconds(1)));
        });

    /// <summary>Limits with one value changed from a set that holds.</summary>
    private static LightsLimits Limits(double currentLimitAmps = 1, double clearingCelsius = 55,
        int tripsToLockout = 3, TimeSpan? staleAge = null, double darkCurrentAmps = 0.05,
        TimeSpan? switchDeadline = null) =>
        new(currentLimitAmps, darkCurrentAmps, heatTripCelsius: 70, clearingCelsius, TimeSpan.FromSeconds(60),
            tripsToLockout, TimeSpan.FromHours(24), ledRatingCelsius: 85, TimeSpan.FromSeconds(1),
            TimeSpan.FromSeconds(2), switchDeadline ?? TimeSpan.FromSeconds(1), staleAge ?? TimeSpan.FromSeconds(5));
}
