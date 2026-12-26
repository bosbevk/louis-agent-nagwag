using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Motors.Protection;

namespace Nagwag.Devices.Drivers.Motors.Loop;

/// <summary>
/// Tells the head's two motors where to stand, and lets them go. A motor that throws becomes the head's fault, and
/// never an exception here.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class HeadPulses(
    IPulseOutput panPulse,
    IPulseOutput tiltPulse,
    SteadyRun run,
    StallWatch stalls,
    HeadState state,
    HeadLimits limits)
{
    private readonly Motor _pan = new(AimAxis.Pan, panPulse);
    private readonly Motor _tilt = new(AimAxis.Tilt, tiltPulse);
    private readonly ReadingFit _fit = new(limits);

    /// <summary>Both motors, in the order they are told anything.</summary>
    private Motor[] Both => [_pan, _tilt];

    /// <summary>
    /// Sends both motors to these angles, and says no when that can't be. A motor with no pulse is first given the one
    /// for where it stands, so it never starts from anywhere else.
    /// </summary>
    public bool TryTurn(SteadyRun.Reading settled, SteadyRun.Reading asked) =>
        Both.All(motor => motor.SentTo is not null || TrySend(motor, settled.DegreesOf(motor.Axis))) &&
        Both.All(motor => TrySend(motor, asked.DegreesOf(motor.Axis)));

    /// <summary>
    /// Holds each motor that has a pulse where it was last read, and says no when that can't be. A reading that can't
    /// be true, or lies past the reach, loses the position, and then no motor is sent anything.
    /// </summary>
    public bool TryHold()
    {
        if (!state.MayHold) return false;

        if (run.Latest is not { } latest || run.Before is not { } before)
        {
            state.LosePosition();
            return false;
        }

        // All are judged before any is sent a pulse, so one wrong reading moves neither.
        var driven = Both.Where(motor => motor.SentTo is not null).ToArray();
        var misread = driven.Where(motor => !MayHoldAt(motor, latest, before)).Select(motor => motor.Axis).ToArray();
        if (misread.Length == 0) return driven.All(motor => TryDrive(motor, latest.DegreesOf(motor.Axis)));

        state.LosePosition(misread);
        return false;
    }

    /// <summary>
    /// Whether a trim could bring this axis's motor from where it stands still onto its aim. One that stands far from
    /// its aim isn't following its pulse, and is never trimmed.
    /// </summary>
    public bool CanTrim(AimAxis axis, SteadyRun.Reading settled, SteadyRun.Reading asked) =>
        TrimmedAngle(MotorOf(axis), settled, asked) is not null;

    /// <summary>Trims this axis's pulse by how far it stands from its aim, and says no when that can't be.</summary>
    public bool TryTrim(AimAxis axis, SteadyRun.Reading settled, SteadyRun.Reading asked) =>
        TrimmedAngle(MotorOf(axis), settled, asked) is { } trimmed && TrySend(MotorOf(axis), trimmed);

    /// <summary>
    /// Whether each motor stands about where its pulse asks. One that stands further off hasn't landed beside its aim,
    /// however still it is.
    /// </summary>
    public bool AreFollowed(SteadyRun.Reading settled) => Both.All(motor =>
        motor.SentTo is { } asked && !stalls.IsOff(settled.DegreesOf(motor.Axis), asked));

    /// <summary>
    /// Lets go of each motor with one of these stalls, and of each that is too warm or can't be read for its warmth. It
    /// gives every fault that was for, the first one first, or nothing when neither was let go.
    /// </summary>
    public IReadOnlyList<HeadFault> LetGoOfFaulty(IReadOnlyList<HeadFault> found)
    {
        foreach (var motor in Both.Where(motor => found.Any(stall => stall.Axis == motor.Axis))) Stop(motor);

        // A motor just let go for its stall isn't told a second time.
        var warmth = state.Warmth;
        var warm = Both.Where(motor => motor.SentTo is not null && warmth.ReasonOf(motor.Axis) is not null).ToArray();
        foreach (var motor in warm) Stop(motor);

        return warm.Length > 0 ? [.. found, .. warmth.Faults] : found;
    }

    /// <summary>
    /// Gives the stall of each motor that has one, by where this pass read it, and lets go of none. A stall too many
    /// locks the head out, and a motor that is about to be held stalls sooner.
    /// </summary>
    public IReadOnlyList<HeadFault> FindStalls(bool isAboutToHold)
    {
        // The last reading of a head that is lost may be an old one, or from when the motors had no power. It says
        // nothing of a stall, and both motors are let go in this pass anyway.
        if (state.IsPositionLost || run.Latest is not { } latest) return [];

        // Both are looked at before either is stopped, each on its own time.
        var stalled = Both
            .Where(motor =>
                stalls.HasStalled(motor.Axis, latest.DegreesOf(motor.Axis), motor.SentTo, isAboutToHold))
            .ToArray();
        if (stalled.Length == 0) return [];

        // Before either is stopped, since a stop that hangs must still leave the head locked out.
        if (stalls.AreTooMany) state.LockOut();
        return [.. stalled.Select(motor => new HeadFault(PartReason.OverCurrent, motor.Axis))];
    }

    /// <summary>Tells both motors to stop, the second even when the first can't be.</summary>
    public void StopBoth()
    {
        foreach (var motor in Both) Stop(motor);
    }

    /// <summary>Tells this axis's motor to stop, and keeps whether it did.</summary>
    public void Stop(AimAxis axis) => Stop(MotorOf(axis));

    /// <summary>The motor of this axis.</summary>
    private Motor MotorOf(AimAxis axis) => Both.Single(motor => motor.Axis == axis);

    /// <summary>The angle this motor's pulse asks for once it is trimmed, or none when a trim can't help it.</summary>
    private double? TrimmedAngle(Motor motor, SteadyRun.Reading settled, SteadyRun.Reading asked)
    {
        double aim = asked.DegreesOf(motor.Axis);
        double error = aim - settled.DegreesOf(motor.Axis);
        if (motor.SentTo is not { } sentTo || Math.Abs(error) > limits.StallBandDegrees) return null;

        // All of a turn's trims together stay this close to the aim, however many there are.
        int way = Math.Sign(error);
        double room = limits.StallBandDegrees - way * (sentTo - aim);

        // A smaller change is one the motor wouldn't answer.
        double smallest = limits.CalibrationOf(motor.Axis).DegreesOf(limits.SmallestTrimMicroseconds);
        return room < smallest ? null : sentTo + way * Math.Min(Math.Max(Math.Abs(error), smallest), room);
    }

    /// <summary>Whether this motor may be held where it was last read, given the reading before that.</summary>
    private bool MayHoldAt(Motor motor, SteadyRun.Reading latest, SteadyRun.Reading before) =>
        motor.SentTo is { } asked &&
        _fit.Fits(motor.Axis, latest.DegreesOf(motor.Axis), before.DegreesOf(motor.Axis), asked);

    /// <summary>Tells one motor to stop, and keeps whether it did.</summary>
    private void Stop(Motor motor)
    {
        var before = state.PulseOf(motor.Axis);
        motor.SentTo = null;

        try
        {
            motor.Output.StopPulse();
            state.KeepOff(motor.Axis);
        }
        catch (Exception)
        {
            state.KeepFailedCall(motor.Axis);
        }

        // Letting go of a motor can move it, so what was read before no longer counts. A stop that changed nothing
        // moved nothing.
        if (state.PulseOf(motor.Axis) != before) run.StartAgain();
    }

    /// <summary>
    /// Sends one motor the pulse of a turn for this angle, and says no when it couldn't, or when the head may not turn
    /// now.
    /// </summary>
    // Asked before every such pulse, since a fault may have come after the caller asked, or with the pulse before.
    private bool TrySend(Motor motor, double degrees) =>
        state.CheckPosition().Reason is null && TryDrive(motor, degrees);

    /// <summary>
    /// Gives one motor the pulse for this angle, and says no when it couldn't. Whether it may have one is asked first.
    /// </summary>
    private bool TryDrive(Motor motor, double degrees)
    {
        // The same pulse once more moves nothing, so what was read before it still counts.
        if (!degrees.Equals(motor.SentTo)) run.StartAgain();
        motor.SentTo = degrees;

        try
        {
            motor.Output.SendPulse(limits.CalibrationOf(motor.Axis).PulseAt(degrees));
            state.KeepDriving(motor.Axis);
            return true;
        }
        catch (Exception)
        {
            state.KeepFailedCall(motor.Axis);
            return false;
        }
    }

    /// <summary>One motor, and the angle its pulse now asks for, or none.</summary>
    private sealed class Motor(AimAxis axis, IPulseOutput output)
    {
        /// <summary>Which way it turns the head.</summary>
        public AimAxis Axis => axis;

        /// <summary>Where its pulses go.</summary>
        public IPulseOutput Output => output;

        /// <summary>The angle its pulse asks for, or none while it has no pulse.</summary>
        public double? SentTo { get; set; }
    }
}
