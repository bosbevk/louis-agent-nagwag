using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Drivers.Motors.Hardware;

/// <summary>
/// The limits of the head and its two motors, stated in code, so no setting reaches them: how far it may turn, when a
/// turn has landed, is late or is stuck, how warm a motor may get, and how the switch on the motors' power must behave.
/// Every angle in them is the head's.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record HeadLimits
{
    private const double LowestTooWarmCelsius = 40;
    private const double HighestTooWarmCelsius = 50;

    /// <summary>
    /// The provisional limits, from the makers' sheets and arithmetic, until the bench measures the head's own.
    /// </summary>
    // A read of one angle takes about 4 ms, and about 7 after a failed one, and two at their deadline still fit the
    // switch's gap. The motor turns 90 degrees in about 0.3 s, so a stall is judged after more than that. The stall's
    // band covers the maker's 3 degrees of travel error, 1 of centring, 0.45 of dead band and our own steady band. A
    // move has room for itself and two trims, about a second each. The heat limit is the maker's 50 °C less what a
    // probe on the case reads low.
    public static HeadLimits Provisional { get; } = new(
        MotorCalibration.Provisional, MotorCalibration.Provisional,
        new AimReach(new AngleRange(-35, 35), new AngleRange(-35, 35)),
        loopPeriod: TimeSpan.FromMilliseconds(50), angleReadDeadline: TimeSpan.FromMilliseconds(80),
        steadyTime: TimeSpan.FromMilliseconds(200), steadyReadings: 3, steadyBandDegrees: 1,
        settleBound: TimeSpan.FromSeconds(1), moveBound: TimeSpan.FromSeconds(3), trimsPerMove: 2,
        smallestTrimMicroseconds: 5, stallBandDegrees: 6, stallTime: TimeSpan.FromMilliseconds(500),
        stallsToLockout: 3, stallWindow: TimeSpan.FromMinutes(10), tooWarmCelsius: 45,
        sampleReadPeriod: TimeSpan.FromSeconds(2), sampleReadDeadline: TimeSpan.FromMilliseconds(1500),
        sampleStaleAge: TimeSpan.FromSeconds(7), longestEdgeGap: TimeSpan.FromMilliseconds(250),
        shortestSwitchHold: TimeSpan.FromMilliseconds(350), supplyCloseTime: TimeSpan.FromMilliseconds(200),
        supplyOpenTime: TimeSpan.FromSeconds(1), supplySettleTime: TimeSpan.FromMilliseconds(200));

    /// <summary>Limits that hold together, or a refusal naming the one that doesn't.</summary>
    public HeadLimits(MotorCalibration panCalibration, MotorCalibration tiltCalibration, AimReach reach,
        TimeSpan loopPeriod, TimeSpan angleReadDeadline, TimeSpan steadyTime, int steadyReadings,
        double steadyBandDegrees, TimeSpan settleBound, TimeSpan moveBound, int trimsPerMove,
        double smallestTrimMicroseconds, double stallBandDegrees, TimeSpan stallTime, int stallsToLockout,
        TimeSpan stallWindow, double tooWarmCelsius, TimeSpan sampleReadPeriod, TimeSpan sampleReadDeadline,
        TimeSpan sampleStaleAge, TimeSpan longestEdgeGap, TimeSpan shortestSwitchHold, TimeSpan supplyCloseTime,
        TimeSpan supplyOpenTime, TimeSpan supplySettleTime)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(loopPeriod, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(angleReadDeadline, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(steadyTime, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(steadyReadings, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(trimsPerMove);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(stallTime, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(stallsToLockout, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(stallWindow, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(sampleReadPeriod, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(sampleReadDeadline, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(supplyCloseTime, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(supplySettleTime, TimeSpan.Zero);
        if (!double.IsFinite(steadyBandDegrees) || steadyBandDegrees <= 0)
            throw new ArgumentOutOfRangeException(nameof(steadyBandDegrees));
        if (!double.IsFinite(smallestTrimMicroseconds) || smallestTrimMicroseconds <= 0)
            throw new ArgumentOutOfRangeException(nameof(smallestTrimMicroseconds));

        // The probe reads a little less than the motor's case, so its limit never goes above the maker's 50 °C. Under
        // 40 °C, a healthy motor in a warm room would be stopped.
        if (tooWarmCelsius is not (>= LowestTooWarmCelsius and <= HighestTooWarmCelsius))
            throw new ArgumentOutOfRangeException(nameof(tooWarmCelsius));

        // A head must be able to stand steady before it is called unsettled.
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(settleBound, steadyTime);

        // A motor that stands steady is never called stuck.
        if (!double.IsFinite(stallBandDegrees) || stallBandDegrees <= steadyBandDegrees)
            throw new ArgumentOutOfRangeException(nameof(stallBandDegrees));

        // A stuck motor is let go as a stall, before its turn could end as late, which would hold it.
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(moveBound, stallTime);

        // Two slow reads that are still in time are never taken for a standstill.
        ArgumentOutOfRangeException.ThrowIfLessThan(longestEdgeGap, loopPeriod + angleReadDeadline * 2);

        // The switch can't open and close again before a standstill is noticed, and is given longer to open than it
        // may stay closed.
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(shortestSwitchHold, longestEdgeGap);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(supplyOpenTime, shortestSwitchHold);

        // A round reads both probes, one after the other. The next one starts with the period, or straight after a
        // round that took longer. So a sample may be one such gap and one more round old before the next one lands.
        var longestRound = sampleReadDeadline * 2;
        var longestGap = sampleReadPeriod > longestRound ? sampleReadPeriod : longestRound;
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(sampleStaleAge, longestGap + longestRound);

        // Each motor must be readable across its axis's reach, and able to be driven a little past it, since a trim
        // may ask for a pulse up to a stall's band from the aim's own.
        if (!panCalibration.CanRead(reach.Pan) || !panCalibration.CanDrive(reach.Pan, stallBandDegrees))
            throw new ArgumentOutOfRangeException(nameof(panCalibration));
        if (!tiltCalibration.CanRead(reach.Tilt) || !tiltCalibration.CanDrive(reach.Tilt, stallBandDegrees))
            throw new ArgumentOutOfRangeException(nameof(tiltCalibration));

        PanCalibration = panCalibration;
        TiltCalibration = tiltCalibration;
        Reach = reach;
        LoopPeriod = loopPeriod;
        AngleReadDeadline = angleReadDeadline;
        SteadyTime = steadyTime;
        SteadyReadings = steadyReadings;
        SteadyBandDegrees = steadyBandDegrees;
        SettleBound = settleBound;
        MoveBound = moveBound;
        TrimsPerMove = trimsPerMove;
        SmallestTrimMicroseconds = smallestTrimMicroseconds;
        StallBandDegrees = stallBandDegrees;
        StallTime = stallTime;
        StallsToLockout = stallsToLockout;
        StallWindow = stallWindow;
        TooWarmCelsius = tooWarmCelsius;
        SampleReadPeriod = sampleReadPeriod;
        SampleReadDeadline = sampleReadDeadline;
        SampleStaleAge = sampleStaleAge;
        LongestEdgeGap = longestEdgeGap;
        ShortestSwitchHold = shortestSwitchHold;
        SupplyCloseTime = supplyCloseTime;
        SupplyOpenTime = supplyOpenTime;
        SupplySettleTime = supplySettleTime;
    }

    /// <summary>How the turning motor's volts and pulses stand for the head's pan.</summary>
    public MotorCalibration PanCalibration { get; }

    /// <summary>How the nodding motor's volts and pulses stand for the head's tilt.</summary>
    public MotorCalibration TiltCalibration { get; }

    /// <summary>How far the head may turn from home on each axis.</summary>
    public AimReach Reach { get; }

    /// <summary>The longest the loop waits between the starts of two passes.</summary>
    public TimeSpan LoopPeriod { get; }

    /// <summary>How long one read of one motor's angle may take before the angle can't be read.</summary>
    public TimeSpan AngleReadDeadline { get; }

    /// <summary>How long the readings must agree before the head stands still.</summary>
    public TimeSpan SteadyTime { get; }

    /// <summary>How many readings in a row must agree before the head stands still.</summary>
    public int SteadyReadings { get; }

    /// <summary>How far apart, in degrees, readings that agree may be on one axis.</summary>
    public double SteadyBandDegrees { get; }

    /// <summary>How long the head may take to stand still once it should.</summary>
    public TimeSpan SettleBound { get; }

    /// <summary>How long a turn may take before it is ended.</summary>
    public TimeSpan MoveBound { get; }

    /// <summary>How many times one turn may correct a motor's pulse.</summary>
    public int TrimsPerMove { get; }

    /// <summary>The smallest change of a pulse that a motor answers.</summary>
    public double SmallestTrimMicroseconds { get; }

    /// <summary>How far a motor may stand from the angle its pulse asks before it isn't following.</summary>
    public double StallBandDegrees { get; }

    /// <summary>How long a motor may not follow its pulse before it has stalled.</summary>
    public TimeSpan StallTime { get; }

    /// <summary>How many stalls within the window lock the head out.</summary>
    public int StallsToLockout { get; }

    /// <summary>The window a stall counts in.</summary>
    public TimeSpan StallWindow { get; }

    /// <summary>What the probe on a motor's case reads when that motor is let go.</summary>
    public double TooWarmCelsius { get; }

    /// <summary>How often both motors' temperatures are read.</summary>
    public TimeSpan SampleReadPeriod { get; }

    /// <summary>How long one read of one temperature may take.</summary>
    public TimeSpan SampleReadDeadline { get; }

    /// <summary>How old the last temperatures may grow before they count as unread.</summary>
    public TimeSpan SampleStaleAge { get; }

    /// <summary>
    /// The longest the switch may go between two heartbeat edges before a standstill is suspected. Two angle readings
    /// further apart than this don't count as one steady run either.
    /// </summary>
    public TimeSpan LongestEdgeGap { get; }

    /// <summary>The shortest the switch stays closed after its last heartbeat edge.</summary>
    public TimeSpan ShortestSwitchHold { get; }

    /// <summary>How soon the motors' power must be there once the edges run.</summary>
    public TimeSpan SupplyCloseTime { get; }

    /// <summary>How soon the motors' power must be gone once the edges stop.</summary>
    public TimeSpan SupplyOpenTime { get; }

    /// <summary>How long the power must have been back before an angle wire's reading counts.</summary>
    public TimeSpan SupplySettleTime { get; }

    /// <summary>
    /// The longest a caller waits for its turn to end, whatever the loop does: a little more than the longest turn
    /// takes.
    /// </summary>
    public TimeSpan LongestCall => MoveBound + SettleBound + 2 * LongestEdgeGap;

    /// <summary>How this axis's motor speaks.</summary>
    public MotorCalibration CalibrationOf(AimAxis axis) => axis switch
    {
        AimAxis.Pan => PanCalibration,
        AimAxis.Tilt => TiltCalibration,
        _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, null)
    };
}
