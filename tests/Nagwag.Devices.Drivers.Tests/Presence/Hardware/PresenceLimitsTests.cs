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

    /// <summary>
    /// A heat sensor stale age no longer than two reads of the line could call a working line unheard when one read
    /// comes a period late, while one just over it is kept.
    /// </summary>
    [Test]
    public void AHeatLineStaleAgeOfTwoPeriodsOrLess_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Limits(heatLineStaleAge: Period * 2),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("heatLineStaleAge"));
            Assert.That(Limits(heatLineStaleAge: Period * 2 + Tick).HeatLineStaleAge, Is.EqualTo(Period * 2 + Tick));
        });

    /// <summary>
    /// A sighting held no longer than one read of the lines would end by the next one, so such a hold is refused, while
    /// one just over it is kept.
    /// </summary>
    [Test]
    public void ASightingHoldOfOnePeriodOrLess_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Limits(sightingHold: Period),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("sightingHold"));
            Assert.That(Limits(sightingHold: Period + Tick).SightingHold, Is.EqualTo(Period + Tick));
        });

    /// <summary>
    /// A silent link is dropped only after its silence has made the radar unheard, so a silence bound no longer than
    /// the stale age is refused, while one just over it is kept.
    /// </summary>
    [Test]
    public void ALinkSilenceBoundAtOrUnderTheStaleAge_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Limits(staleAge: TimeSpan.FromSeconds(2), linkSilenceBound: TimeSpan.FromSeconds(2)),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("linkSilenceBound"));
            Assert.That(
                Limits(staleAge: TimeSpan.FromSeconds(2), linkSilenceBound: TimeSpan.FromSeconds(2) + Tick)
                    .LinkSilenceBound,
                Is.EqualTo(TimeSpan.FromSeconds(2) + Tick));
        });

    /// <summary>
    /// The radar keeps reporting someone for its no-one duration after they leave, so a cross-check bound no longer
    /// than that could call a departure a fault, while one just over it is kept.
    /// </summary>
    [Test]
    public void ACrossCheckBoundAtOrUnderTheNoOneDuration_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Limits(crossCheckBound: TimeSpan.FromSeconds(5), noOneDuration: TimeSpan.FromSeconds(5)),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("crossCheckBound"));
            Assert.That(
                Limits(crossCheckBound: TimeSpan.FromSeconds(5) + Tick, noOneDuration: TimeSpan.FromSeconds(5))
                    .CrossCheckBound,
                Is.EqualTo(TimeSpan.FromSeconds(5) + Tick));
            Assert.That(() => Limits(noOneDuration: -Tick),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("noOneDuration"));
            Assert.That(Limits(noOneDuration: TimeSpan.Zero).NoOneDuration, Is.EqualTo(TimeSpan.Zero));
        });

    /// <summary>
    /// The first wait before the radar's link is opened again is never nothing, since a port may not close at once,
    /// and the longest wait is never shorter than the first, while a longest wait equal to the first is kept.
    /// </summary>
    [Test]
    public void AReopenDelayOfNothing_OrALongestUnderTheFirst_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Limits(reopenFirstDelay: TimeSpan.Zero),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("reopenFirstDelay"));
            Assert.That(() => Limits(reopenFirstDelay: Period, reopenMaxDelay: Period - Tick),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("reopenMaxDelay"));
            Assert.That(Limits(reopenFirstDelay: Period, reopenMaxDelay: Period).ReopenMaxDelay, Is.EqualTo(Period));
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
                provisional.CrossCheckBound > provisional.LinesPeriod,
                provisional.CrossCheckBound > provisional.NoOneDuration,
                provisional.ReopenFirstDelay > TimeSpan.Zero,
                provisional.ReopenMaxDelay >= provisional.ReopenFirstDelay,
                provisional.HeatLineStaleAge > provisional.LinesPeriod * 2,
                provisional.LinkSilenceBound > provisional.StaleAge,
                provisional.SightingHold > provisional.LinesPeriod
            },
            Is.All.True);
    }

    /// <summary>Limits with one value changed from a set that holds.</summary>
    private static PresenceLimits Limits(TimeSpan? linesPeriod = null, TimeSpan? stuckHighBound = null,
        TimeSpan? clearingHold = null, int faultsToLatch = 3, TimeSpan? faultWindow = null, TimeSpan? staleAge = null,
        int refusedRunToFault = 5, int goodFramesToRecover = 3, TimeSpan? crossCheckBound = null,
        TimeSpan? noOneDuration = null, TimeSpan? reopenFirstDelay = null, TimeSpan? reopenMaxDelay = null,
        TimeSpan? heatLineStaleAge = null, TimeSpan? linkSilenceBound = null, TimeSpan? sightingHold = null) =>
        new(linesPeriod ?? Period, stuckHighBound ?? TimeSpan.FromSeconds(10),
            clearingHold ?? TimeSpan.FromSeconds(30), faultsToLatch, faultWindow ?? TimeSpan.FromHours(24),
            staleAge ?? TimeSpan.FromSeconds(2), refusedRunToFault, goodFramesToRecover,
            crossCheckBound ?? TimeSpan.FromSeconds(8), noOneDuration ?? TimeSpan.Zero,
            reopenFirstDelay ?? Period, reopenMaxDelay ?? TimeSpan.FromSeconds(10),
            heatLineStaleAge ?? TimeSpan.FromSeconds(2), linkSilenceBound ?? TimeSpan.FromSeconds(6),
            sightingHold ?? TimeSpan.FromSeconds(2));
}
