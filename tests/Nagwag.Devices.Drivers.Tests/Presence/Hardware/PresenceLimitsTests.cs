using Nagwag.Devices.Drivers.Presence.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Presence.Hardware;

/// <summary>Limits that don't hold together are refused, naming the one that doesn't.</summary>
public sealed class PresenceLimitsTests
{
    /// <summary>
    /// A stuck bound no longer than two reads of the line could call a working pulse stuck between two samples,
    /// while one just over it is kept.
    /// </summary>
    [Test]
    public void AStuckBoundOfTwoPeriodsOrLess_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Limits(stuckHighBound: TimeSpan.FromSeconds(1)),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("stuckHighBound"));
            Assert.That(Limits(stuckHighBound: TimeSpan.FromSeconds(1) + TimeSpan.FromTicks(1)).StuckHighBound,
                Is.EqualTo(TimeSpan.FromSeconds(1) + TimeSpan.FromTicks(1)));
        });

    /// <summary>No period, hold or window of no time at all, and no count of faults below one.</summary>
    [Test]
    public void ANumberOfNothing_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Limits(linesPeriod: TimeSpan.Zero),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("linesPeriod"));
            Assert.That(() => Limits(clearingHold: TimeSpan.Zero),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("clearingHold"));
            Assert.That(() => Limits(faultsToLatch: 0),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("faultsToLatch"));
            Assert.That(() => Limits(faultWindow: TimeSpan.Zero),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("faultWindow"));
        });

    /// <summary>The provisional limits hold together.</summary>
    [Test]
    public void TheProvisionalLimits_HoldTogether() =>
        Assert.That(PresenceLimits.Provisional.StuckHighBound,
            Is.GreaterThan(PresenceLimits.Provisional.LinesPeriod * 2));

    /// <summary>Limits with one value changed from a set that holds.</summary>
    private static PresenceLimits Limits(TimeSpan? linesPeriod = null, TimeSpan? stuckHighBound = null,
        TimeSpan? clearingHold = null, int faultsToLatch = 3, TimeSpan? faultWindow = null) =>
        new(linesPeriod ?? TimeSpan.FromMilliseconds(500), stuckHighBound ?? TimeSpan.FromSeconds(10),
            clearingHold ?? TimeSpan.FromSeconds(30), faultsToLatch, faultWindow ?? TimeSpan.FromHours(24));
}
