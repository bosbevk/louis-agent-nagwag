using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Drivers.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Motors.Hardware;

/// <summary>
/// The calibrations and limits the head's tests start from, each with only what a test cares about changed.
/// </summary>
internal static class HeadSamples
{
    /// <summary>
    /// An axis whose motor turns the head through gears, so its volts and its pulse both fall as the head's angle
    /// rises: 22.2 µs and 0.037 V for each degree of the head.
    /// </summary>
    public static MotorCalibration GearedAxis(double homeDegrees = 0, double firstEndVolts = 3.30,
        double secondEndVolts = 0) => new(
        new MotorCalibration.Point(-36, 2.97, new PulseWidth(2300)),
        new MotorCalibration.Point(36, 0.33, new PulseWidth(700)),
        firstEndVolts, secondEndVolts, homeDegrees);

    /// <summary>The provisional limits with these changed.</summary>
    public static HeadLimits Limits(MotorCalibration? panCalibration = null, MotorCalibration? tiltCalibration = null,
        AimReach? reach = null, TimeSpan? loopPeriod = null, TimeSpan? angleReadDeadline = null,
        TimeSpan? steadyTime = null, int? steadyReadings = null, double? steadyBandDegrees = null,
        TimeSpan? settleBound = null, TimeSpan? moveBound = null, int? trimsPerMove = null,
        double? smallestTrimMicroseconds = null, double? stallBandDegrees = null, TimeSpan? stallTime = null,
        int? stallsToLockout = null, TimeSpan? stallWindow = null, double? tooWarmCelsius = null,
        TimeSpan? sampleReadPeriod = null, TimeSpan? sampleReadDeadline = null, TimeSpan? sampleStaleAge = null,
        TimeSpan? longestEdgeGap = null, TimeSpan? shortestSwitchHold = null, TimeSpan? supplyCloseTime = null,
        TimeSpan? supplyOpenTime = null, TimeSpan? supplySettleTime = null)
    {
        var usual = HeadLimits.Provisional;

        return new HeadLimits(panCalibration ?? usual.PanCalibration, tiltCalibration ?? usual.TiltCalibration,
            reach ?? usual.Reach, loopPeriod ?? usual.LoopPeriod, angleReadDeadline ?? usual.AngleReadDeadline,
            steadyTime ?? usual.SteadyTime, steadyReadings ?? usual.SteadyReadings,
            steadyBandDegrees ?? usual.SteadyBandDegrees, settleBound ?? usual.SettleBound,
            moveBound ?? usual.MoveBound, trimsPerMove ?? usual.TrimsPerMove,
            smallestTrimMicroseconds ?? usual.SmallestTrimMicroseconds, stallBandDegrees ?? usual.StallBandDegrees,
            stallTime ?? usual.StallTime, stallsToLockout ?? usual.StallsToLockout, stallWindow ?? usual.StallWindow,
            tooWarmCelsius ?? usual.TooWarmCelsius, sampleReadPeriod ?? usual.SampleReadPeriod,
            sampleReadDeadline ?? usual.SampleReadDeadline, sampleStaleAge ?? usual.SampleStaleAge,
            longestEdgeGap ?? usual.LongestEdgeGap, shortestSwitchHold ?? usual.ShortestSwitchHold,
            supplyCloseTime ?? usual.SupplyCloseTime, supplyOpenTime ?? usual.SupplyOpenTime,
            supplySettleTime ?? usual.SupplySettleTime);
    }
}
