using Nagwag.Devices.Drivers.Presence.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Presence.Hardware;

/// <summary>Limits that don't hold together are refused, naming the one that doesn't.</summary>
public sealed class PresenceLimitsTests
{
    private static readonly TimeSpan Period = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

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

    /// <summary>
    /// A stale age or a cross-check bound no longer than one read of the lines could call a working radar faulty
    /// between two reads of its line, while one just over it is kept.
    /// </summary>
    [Test]
    public void AStaleAgeOrCrossCheckBoundOfOnePeriodOrLess_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Limits(staleAge: Period),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("staleAge"));
            Assert.That(Limits(staleAge: Period + Tick).StaleAge, Is.EqualTo(Period + Tick));
            Assert.That(() => Limits(crossCheckBound: Period),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("crossCheckBound"));
            Assert.That(Limits(crossCheckBound: Period + Tick).CrossCheckBound, Is.EqualTo(Period + Tick));
        });

    /// <summary>No period, hold or window of no time at all, and no count of faults or frames below one.</summary>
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
            Assert.That(() => Limits(refusedRunToFault: 0),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("refusedRunToFault"));
            Assert.That(() => Limits(goodFramesToRecover: 0),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName")
                    .EqualTo("goodFramesToRecover"));
        });

    /// <summary>The provisional limits hold together.</summary>
    [Test]
    public void TheProvisionalLimits_HoldTogether()
    {
        var provisional = PresenceLimits.Provisional;

        Assert.That(
            new[]
            {
                provisional.StuckHighBound > provisional.LinesPeriod * 2,
                provisional.StaleAge > provisional.LinesPeriod,
                provisional.CrossCheckBound > provisional.LinesPeriod
            },
            Is.All.True);
    }

    /// <summary>Limits with one value changed from a set that holds.</summary>
    private static PresenceLimits Limits(TimeSpan? linesPeriod = null, TimeSpan? stuckHighBound = null,
        TimeSpan? clearingHold = null, int faultsToLatch = 3, TimeSpan? faultWindow = null, TimeSpan? staleAge = null,
        int refusedRunToFault = 5, int goodFramesToRecover = 3, TimeSpan? crossCheckBound = null) =>
        new(linesPeriod ?? Period, stuckHighBound ?? TimeSpan.FromSeconds(10),
            clearingHold ?? TimeSpan.FromSeconds(30), faultsToLatch, faultWindow ?? TimeSpan.FromHours(24),
            staleAge ?? TimeSpan.FromSeconds(2), refusedRunToFault, goodFramesToRecover,
            crossCheckBound ?? TimeSpan.FromSeconds(2));
}
