using Nagwag.Devices.Drivers.Presence.Hardware;
using NUnit.Framework.Constraints;
using static Nagwag.Devices.Drivers.Tests.Presence.Hardware.SampleLimits;

namespace Nagwag.Devices.Drivers.Tests.Presence.Hardware;

/// <summary>Limits that don't hold together are refused, naming the one that doesn't.</summary>
public sealed class PresenceLimitsTests
{
    private static readonly TimeSpan Period = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);
    private static readonly PresenceLimits Own = PresenceLimits.Provisional;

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
            Assert.That(Limits(crossCheckBound: Period + Tick, noOneDuration: TimeSpan.Zero).CrossCheckBound,
                Is.EqualTo(Period + Tick));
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
    /// A stuck line that clears by the time its sighting ends could be trusted while it still says the fault's
    /// sighting, so a clearing hold no longer than the sighting's is refused, while one just over it is kept.
    /// </summary>
    [Test]
    public void AClearingHoldAtOrUnderTheSightingHold_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Limits(clearingHold: TimeSpan.FromSeconds(3), sightingHold: TimeSpan.FromSeconds(3)),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("clearingHold"));
            Assert.That(
                Limits(clearingHold: TimeSpan.FromSeconds(3) + Tick, sightingHold: TimeSpan.FromSeconds(3))
                    .ClearingHold,
                Is.EqualTo(TimeSpan.FromSeconds(3) + Tick));
        });

    /// <summary>
    /// A low that lasts after one read would count every touch of a loose wire, so a lasting low of one period or less
    /// is refused, while one just over it is kept.
    /// </summary>
    [Test]
    public void ALastingLowOfOnePeriodOrLess_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Limits(lastingLow: Period),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("lastingLow"));
            Assert.That(Limits(lastingLow: Period + Tick).LastingLow, Is.EqualTo(Period + Tick));
        });

    /// <summary>
    /// A low as long as the stuck bound could never save a working line from being called stuck, so it is refused,
    /// while one just under it is kept.
    /// </summary>
    [Test]
    public void ALastingLowAtOrOverTheStuckBound_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Limits(stuckHighBound: TimeSpan.FromSeconds(4), lastingLow: TimeSpan.FromSeconds(4)),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("lastingLow"));
            Assert.That(
                Limits(stuckHighBound: TimeSpan.FromSeconds(4), lastingLow: TimeSpan.FromSeconds(4) - Tick).LastingLow,
                Is.EqualTo(TimeSpan.FromSeconds(4) - Tick));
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
            Assert.That(() => Limits(unreadableNoteGap: TimeSpan.Zero),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("unreadableNoteGap"));
            Assert.That(() => Limits(refusedRunToFault: 0),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("refusedRunToFault"));
            Assert.That(() => Limits(goodFramesToRecover: 0),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName")
                    .EqualTo("goodFramesToRecover"));
        });

    /// <summary>
    /// Made from settings, the driver takes its own seven numbers, and a stricter one, by itself refuses the least bit
    /// looser, and takes neither more nor fewer faults, nor another window, before it gives a sensor up.
    /// </summary>
    [Test]
    public void LimitsMadeFromSettings_AreNeverLooserThanTheDriversOwn() =>
        Assert.Multiple(() =>
        {
            Assert.That(CreateWith(), Is.EqualTo(PresenceLimits.Provisional));
            Assert.That(CreateWith(linesPeriod: Own.LinesPeriod / 2).LinesPeriod, Is.EqualTo(Own.LinesPeriod / 2));
            Assert.That(() => CreateWith(linesPeriod: Own.LinesPeriod + Tick), RefusedFor("linesPeriod"));
            Assert.That(() => CreateWith(linkSilenceBound: Own.LinkSilenceBound + Tick),
                RefusedFor("linkSilenceBound"));
            Assert.That(() => CreateWith(reopenFirstDelay: Own.ReopenFirstDelay + Tick),
                RefusedFor("reopenFirstDelay"));
            Assert.That(() => CreateWith(reopenMaxDelay: Own.ReopenMaxDelay + Tick), RefusedFor("reopenMaxDelay"));
            Assert.That(() => CreateWith(faultsToLatch: Own.FaultsToLatch + 1), RefusedFor("faultsToLatch"));
            Assert.That(() => CreateWith(faultsToLatch: Own.FaultsToLatch - 1), RefusedFor("faultsToLatch"));
            Assert.That(() => CreateWith(faultWindow: Own.FaultWindow + Tick), RefusedFor("faultWindow"));
            Assert.That(() => CreateWith(faultWindow: Own.FaultWindow - Tick), RefusedFor("faultWindow"));
        });

    /// <summary>Settings that don't hold together are refused the same way.</summary>
    [Test]
    public void LimitsMadeFromSettingsInAWrongOrder_AreRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => CreateWith(reopenMaxDelay: Own.ReopenFirstDelay - Tick), RefusedFor("reopenMaxDelay"));
            Assert.That(() => CreateWith(linkSilenceBound: Own.StaleAge), RefusedFor("linkSilenceBound"));
            Assert.That(() => CreateWith(unreadableNoteGap: TimeSpan.Zero), RefusedFor("unreadableNoteGap"));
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
                provisional.SightingHold > provisional.LinesPeriod,
                provisional.ClearingHold > provisional.SightingHold,
                provisional.LastingLow > provisional.LinesPeriod,
                provisional.LastingLow < provisional.StuckHighBound,
                provisional.UnreadableNoteGap > TimeSpan.Zero
            },
            Is.All.True);
    }

    /// <summary>Limits made as the settings make them, each number the driver's own unless given.</summary>
    private static PresenceLimits CreateWith(TimeSpan? linesPeriod = null, TimeSpan? linkSilenceBound = null,
        int? faultsToLatch = null, TimeSpan? faultWindow = null, TimeSpan? reopenFirstDelay = null,
        TimeSpan? reopenMaxDelay = null, TimeSpan? unreadableNoteGap = null) =>
        PresenceLimits.Create(linesPeriod: linesPeriod ?? Own.LinesPeriod,
            linkSilenceBound: linkSilenceBound ?? Own.LinkSilenceBound,
            faultsToLatch: faultsToLatch ?? Own.FaultsToLatch, faultWindow: faultWindow ?? Own.FaultWindow,
            reopenFirstDelay: reopenFirstDelay ?? Own.ReopenFirstDelay,
            reopenMaxDelay: reopenMaxDelay ?? Own.ReopenMaxDelay,
            unreadableNoteGap: unreadableNoteGap ?? Own.UnreadableNoteGap);

    /// <summary>A refusal that names this number.</summary>
    private static Constraint RefusedFor(string number) =>
        Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo(number);
}
