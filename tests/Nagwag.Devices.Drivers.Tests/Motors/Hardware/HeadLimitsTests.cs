using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Drivers.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Motors.Hardware;

/// <summary>The head's limits hold together, or are refused naming the one that doesn't.</summary>
public sealed class HeadLimitsTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>
    /// Each relation broken, just past its edge and at it, with the limit its refusal names. Two slow reads that just
    /// fill the switch's gap still hold, so that one is broken past its edge alone.
    /// </summary>
    private static IEnumerable<TestCaseData> BrokenRelations()
    {
        yield return Broken("settleBound", "a settle bound as long as the steady time",
            () => HeadSamples.Limits(steadyTime: Seconds(1), settleBound: Seconds(1)));
        yield return Broken("settleBound", "a settle bound under the steady time",
            () => HeadSamples.Limits(steadyTime: Seconds(1), settleBound: Seconds(1) - Tick));
        yield return Broken("stallBandDegrees", "a stall band as wide as the steady band",
            () => HeadSamples.Limits(steadyBandDegrees: 2, stallBandDegrees: 2));
        yield return Broken("stallBandDegrees", "a stall band inside the steady band",
            () => HeadSamples.Limits(steadyBandDegrees: 2, stallBandDegrees: 1.99));
        yield return Broken("moveBound", "a move bound as long as the stall time",
            () => HeadSamples.Limits(stallTime: Seconds(2), moveBound: Seconds(2)));
        yield return Broken("moveBound", "a move bound under the stall time",
            () => HeadSamples.Limits(stallTime: Seconds(2), moveBound: Seconds(2) - Tick));
        yield return Broken("longestEdgeGap", "an edge gap under a period and two reads",
            () => HeadSamples.Limits(loopPeriod: Milliseconds(50), angleReadDeadline: Milliseconds(80),
                longestEdgeGap: Milliseconds(210) - Tick));
        yield return Broken("shortestSwitchHold", "a switch hold as long as the edge gap",
            () => HeadSamples.Limits(longestEdgeGap: Milliseconds(300), shortestSwitchHold: Milliseconds(300)));
        yield return Broken("shortestSwitchHold", "a switch hold under the edge gap",
            () => HeadSamples.Limits(longestEdgeGap: Milliseconds(300), shortestSwitchHold: Milliseconds(300) - Tick));
        yield return Broken("supplyOpenTime", "an open time as long as the switch's hold",
            () => HeadSamples.Limits(shortestSwitchHold: Milliseconds(400), supplyOpenTime: Milliseconds(400)));
        yield return Broken("supplyOpenTime", "an open time under the switch's hold",
            () => HeadSamples.Limits(shortestSwitchHold: Milliseconds(400), supplyOpenTime: Milliseconds(400) - Tick));
        yield return Broken("sampleStaleAge", "a stale age of two rounds, each longer than the period",
            () => HeadSamples.Limits(sampleReadPeriod: Seconds(2), sampleReadDeadline: Seconds(1.5),
                sampleStaleAge: Seconds(6)));
        yield return Broken("sampleStaleAge", "a stale age under two rounds, each longer than the period",
            () => HeadSamples.Limits(sampleReadPeriod: Seconds(2), sampleReadDeadline: Seconds(1.5),
                sampleStaleAge: Seconds(6) - Tick));
        yield return Broken("sampleStaleAge", "a stale age of a period and one shorter round",
            () => HeadSamples.Limits(sampleReadPeriod: Seconds(4), sampleReadDeadline: Seconds(1.5),
                sampleStaleAge: Seconds(7)));
    }

    /// <summary>Limits that would let one protection hide another are refused, naming the one that is wrong.</summary>
    [TestCaseSource(nameof(BrokenRelations))]
    public void LimitsThatBreakARelation_AreRefused(string refused, Func<HeadLimits> make) =>
        Assert.That(() => make(), Refuses(refused));

    /// <summary>Limits just inside each relation are kept, so none is refused for being close.</summary>
    [Test]
    public void LimitsJustInsideEachRelation_AreKept() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => HeadSamples.Limits(steadyTime: Seconds(1), settleBound: Seconds(1) + Tick),
                Throws.Nothing);
            Assert.That(() => HeadSamples.Limits(steadyBandDegrees: 2, stallBandDegrees: 2.01), Throws.Nothing);
            Assert.That(() => HeadSamples.Limits(stallTime: Seconds(2), moveBound: Seconds(2) + Tick), Throws.Nothing);
            Assert.That(
                () => HeadSamples.Limits(loopPeriod: Milliseconds(50), angleReadDeadline: Milliseconds(80),
                    longestEdgeGap: Milliseconds(210)), Throws.Nothing);
            Assert.That(
                () => HeadSamples.Limits(longestEdgeGap: Milliseconds(300),
                    shortestSwitchHold: Milliseconds(300) + Tick), Throws.Nothing);
            Assert.That(
                () => HeadSamples.Limits(shortestSwitchHold: Milliseconds(400),
                    supplyOpenTime: Milliseconds(400) + Tick), Throws.Nothing);
            Assert.That(
                () => HeadSamples.Limits(sampleReadPeriod: Seconds(2), sampleReadDeadline: Seconds(1.5),
                    sampleStaleAge: Seconds(6) + Tick), Throws.Nothing);
            Assert.That(
                () => HeadSamples.Limits(sampleReadPeriod: Seconds(4), sampleReadDeadline: Seconds(1.5),
                    sampleStaleAge: Seconds(7) + Tick), Throws.Nothing);
        });

    /// <summary>
    /// A calibration whose wire would run past the motor's ends inside the reach, the margin for a reading that is a
    /// little off counted, is refused at whichever end it runs past, on the axis that has it.
    /// </summary>
    [Test]
    public void AReachPastTheMotorsEnds_IsRefused() =>
        Assert.Multiple(() =>
        {
            // The wire reads 0.367 V at one end of the reach and 2.933 V at the other.
            Assert.That(() => HeadSamples.Limits(HeadSamples.GearedAxis(secondEndVolts: 0.27)),
                Refuses("panCalibration"));
            Assert.That(() => HeadSamples.Limits(tiltCalibration: HeadSamples.GearedAxis(firstEndVolts: 3.03)),
                Refuses("tiltCalibration"));
            Assert.That(
                () => HeadSamples.Limits(HeadSamples.GearedAxis(firstEndVolts: 3.04, secondEndVolts: 0.26)),
                Throws.Nothing);
        });

    /// <summary>
    /// A calibration that would ask for a pulse no motor takes, somewhere in the reach and a stall's band beyond it, is
    /// refused at either end, though its volts fit.
    /// </summary>
    [Test]
    public void AReachPastTheMotorsPulses_IsRefused() =>
        Assert.Multiple(() =>
        {
            // The volts fit on both, so only the pulses can refuse them.
            Assert.That(HeadSamples.GearedAxis(homeDegrees: -5).CanRead(HeadLimits.Provisional.Reach.Pan), Is.True);
            Assert.That(HeadSamples.GearedAxis(homeDegrees: 5).CanRead(HeadLimits.Provisional.Reach.Pan), Is.True);
            Assert.That(() => HeadSamples.Limits(HeadSamples.GearedAxis(homeDegrees: -5)), Refuses("panCalibration"));
            Assert.That(() => HeadSamples.Limits(HeadSamples.GearedAxis(homeDegrees: 5)), Refuses("panCalibration"));
            Assert.That(() => HeadSamples.Limits(tiltCalibration: HeadSamples.GearedAxis(homeDegrees: 5)),
                Refuses("tiltCalibration"));
            Assert.That(
                () => HeadSamples.Limits(HeadSamples.GearedAxis(homeDegrees: -3),
                    HeadSamples.GearedAxis(homeDegrees: 3)), Throws.Nothing);
        });

    /// <summary>A heat limit a step of the probe outside 40 to 50 °C is refused, as is one that isn't finite.</summary>
    [TestCase(39.9375)]
    [TestCase(50.0625)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void AHeatLimitOutsideItsBounds_IsRefused(double celsius) =>
        Assert.That(() => HeadSamples.Limits(tooWarmCelsius: celsius), Refuses("tooWarmCelsius"));

    /// <summary>A heat limit at either bound is kept as it was given.</summary>
    [TestCase(40)]
    [TestCase(50)]
    public void AHeatLimitAtItsBounds_IsKept(double celsius) =>
        Assert.That(HeadSamples.Limits(tooWarmCelsius: celsius).TooWarmCelsius, Is.EqualTo(celsius));

    /// <summary>No time, count or band of nothing, and no number that isn't one.</summary>
    [Test]
    public void ANumberOfNothing_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => HeadSamples.Limits(loopPeriod: TimeSpan.Zero), Refuses("loopPeriod"));
            Assert.That(() => HeadSamples.Limits(angleReadDeadline: TimeSpan.Zero), Refuses("angleReadDeadline"));
            Assert.That(() => HeadSamples.Limits(steadyTime: TimeSpan.Zero), Refuses("steadyTime"));
            Assert.That(() => HeadSamples.Limits(steadyReadings: 0), Refuses("steadyReadings"));
            Assert.That(() => HeadSamples.Limits(steadyBandDegrees: 0), Refuses("steadyBandDegrees"));
            Assert.That(() => HeadSamples.Limits(trimsPerMove: -1), Refuses("trimsPerMove"));
            Assert.That(() => HeadSamples.Limits(smallestTrimMicroseconds: 0), Refuses("smallestTrimMicroseconds"));
            Assert.That(() => HeadSamples.Limits(smallestTrimMicroseconds: double.NaN),
                Refuses("smallestTrimMicroseconds"));
            Assert.That(() => HeadSamples.Limits(stallBandDegrees: double.NaN), Refuses("stallBandDegrees"));
            Assert.That(() => HeadSamples.Limits(stallBandDegrees: double.PositiveInfinity),
                Refuses("stallBandDegrees"));
            Assert.That(() => HeadSamples.Limits(stallTime: TimeSpan.Zero), Refuses("stallTime"));
            Assert.That(() => HeadSamples.Limits(stallsToLockout: 0), Refuses("stallsToLockout"));
            Assert.That(() => HeadSamples.Limits(stallWindow: TimeSpan.Zero), Refuses("stallWindow"));
            Assert.That(() => HeadSamples.Limits(sampleReadPeriod: TimeSpan.Zero), Refuses("sampleReadPeriod"));
            Assert.That(() => HeadSamples.Limits(sampleReadDeadline: TimeSpan.Zero), Refuses("sampleReadDeadline"));
            Assert.That(() => HeadSamples.Limits(supplyCloseTime: TimeSpan.Zero), Refuses("supplyCloseTime"));
            Assert.That(() => HeadSamples.Limits(supplySettleTime: TimeSpan.Zero), Refuses("supplySettleTime"));
        });

    /// <summary>The provisional limits are the ones agreed for the head, each written out.</summary>
    [Test]
    public void TheProvisionalLimits_AreTheseNumbers()
    {
        var limits = HeadLimits.Provisional;

        Assert.Multiple(() =>
        {
            Assert.That(limits.Reach, Is.EqualTo(new AimReach(new AngleRange(-35, 35), new AngleRange(-35, 35))));
            Assert.That(limits.LoopPeriod, Is.EqualTo(Milliseconds(50)));
            Assert.That(limits.AngleReadDeadline, Is.EqualTo(Milliseconds(80)));
            Assert.That(limits.SteadyTime, Is.EqualTo(Milliseconds(200)));
            Assert.That(limits.SteadyReadings, Is.EqualTo(3));
            Assert.That(limits.SteadyBandDegrees, Is.EqualTo(1));
            Assert.That(limits.SettleBound, Is.EqualTo(Seconds(1)));
            Assert.That(limits.MoveBound, Is.EqualTo(Seconds(3)));
            Assert.That(limits.TrimsPerMove, Is.EqualTo(2));
            Assert.That(limits.SmallestTrimMicroseconds, Is.EqualTo(5));
            Assert.That(limits.StallBandDegrees, Is.EqualTo(6));
            Assert.That(limits.StallTime, Is.EqualTo(Milliseconds(500)));
            Assert.That(limits.StallsToLockout, Is.EqualTo(3));
            Assert.That(limits.StallWindow, Is.EqualTo(TimeSpan.FromMinutes(10)));
            Assert.That(limits.TooWarmCelsius, Is.EqualTo(45));
            Assert.That(limits.SampleReadPeriod, Is.EqualTo(Seconds(2)));
            Assert.That(limits.SampleReadDeadline, Is.EqualTo(Seconds(1.5)));
            Assert.That(limits.SampleStaleAge, Is.EqualTo(Seconds(7)));
            Assert.That(limits.LongestEdgeGap, Is.EqualTo(Milliseconds(250)));
            Assert.That(limits.ShortestSwitchHold, Is.EqualTo(Milliseconds(350)));
            Assert.That(limits.SupplyCloseTime, Is.EqualTo(Milliseconds(200)));
            Assert.That(limits.SupplyOpenTime, Is.EqualTo(Seconds(1)));
            Assert.That(limits.SupplySettleTime, Is.EqualTo(Milliseconds(200)));
        });
    }

    /// <summary>One broken set, named for what is wrong with it.</summary>
    private static TestCaseData Broken(string refused, string what, Func<HeadLimits> make) =>
        new TestCaseData(refused, make).SetArgDisplayNames(what);

    /// <summary>A refusal that names this limit.</summary>
    private static NUnit.Framework.Constraints.IResolveConstraint Refuses(string limit) =>
        Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo(limit);

    private static TimeSpan Seconds(double seconds) => TimeSpan.FromSeconds(seconds);

    private static TimeSpan Milliseconds(int milliseconds) => TimeSpan.FromMilliseconds(milliseconds);
}
