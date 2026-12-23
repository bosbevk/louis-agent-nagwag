using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Motors.Temperature;

namespace Nagwag.Devices.Drivers.Motors;

/// <summary>
/// What the head's driver holds: where the head last stood still, what each motor's pulse does, and every reason it
/// may not turn. Its health is the first of those reasons.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class HeadState(HeadLimits limits, TimeProvider clock)
{
    /// <summary>What a failed supply is held as. Every other failure is one motor's own and names it.</summary>
    private static readonly HeadFault SupplysFault = new(PartReason.HardwareFault);

    private readonly Lock _gate = new();

    // A program that died may have left a pulse running, so neither motor is off until a stop has said so.
    private PulsePair _pulses = PulsePair.Unknown;

    // Why nobody knows where the head stands, each cause once: the first, and any later one of another motor.
    private readonly List<HeadFault> _losses = [];

    // What only a new start ends, each once and in the order it came.
    private readonly List<HeadFault> _failures = [];

    private WarmthPair _warmth = WarmthPair.Awaited;
    private AimAngles _aim = AimAngles.Home;
    private bool _hasSettled;
    private bool _lockedOut;
    private bool _stopped;
    private long? _lastPassAt;

    /// <summary>Where the head last stood still, in whole degrees, and home until it first has.</summary>
    public AimAngles Aim
    {
        get
        {
            lock (_gate)
                return _aim;
        }
    }

    /// <summary>How the head's position is now, with the first reason held against it.</summary>
    public PartHealth CheckPosition() => FirstFault is { } fault
        ? new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, fault.Reason)
        : PartHealth.Ok(DevicePart.HeadPosition);

    /// <summary>
    /// The first thing held against the head, as its health names it, or none when it may turn. What only a new start
    /// ends comes before what can end by itself, so health never sounds milder than it is.
    /// </summary>
    public HeadFault? FirstFault
    {
        get
        {
            lock (_gate)
                return this switch
                {
                    { _stopped: true } or { _lockedOut: true } => new HeadFault(PartReason.ProtectionLockout),
                    { _failures: [var failure, ..] } => failure,
                    _ when Losses() is [var loss, ..] => loss,
                    { _warmth.First: { } warmth } => warmth,

                    // Last, since a fault found on the way there says more.
                    { _hasSettled: false } => new HeadFault(PartReason.NoResponse),
                    _ => null
                };
        }
    }

    /// <summary>
    /// Every fault the head holds now, a cause before what may follow from it: a lost position, a lockout, what failed
    /// and then the motors' warmth. What is only not known yet is no fault, and neither is the driver's own stop.
    /// </summary>
    public IReadOnlyList<HeadFault> HeldFaults
    {
        get
        {
            lock (_gate)
            {
                // A stop ends the reads, so an angle that doesn't come any more is no news either.
                IReadOnlyList<HeadFault> losses = _stopped ? [] : Losses();
                HeadFault[] lockout = _lockedOut ? [new HeadFault(PartReason.ProtectionLockout)] : [];
                return [.. losses, .. lockout, .. _failures, .. _warmth.Faults];
            }
        }
    }

    /// <summary>How the head's position and the motors' supply are now, both at one moment.</summary>
    public IReadOnlyList<PartHealth> CheckHealth()
    {
        lock (_gate)
        {
            var supply = _failures.Contains(SupplysFault)
                ? new PartHealth(DevicePart.ServoSupply, PartCondition.Unavailable, PartReason.HardwareFault)
                : PartHealth.Ok(DevicePart.ServoSupply);

            return [CheckPosition(), supply];
        }
    }

    /// <summary>
    /// Keeps that the motors' supply isn't to be trusted: its switch failed a check, or one of its two wires threw.
    /// Only a new start clears that.
    /// </summary>
    public void KeepFailedSupply()
    {
        lock (_gate)
            KeepFailure(SupplysFault);
    }

    /// <summary>
    /// Whether a motor that has a pulse may be given one that holds it where it stands. Fewer reasons forbid that than
    /// a turn, since letting go of a good motor for another's fault would only let the head sag.
    /// </summary>
    public bool MayHold
    {
        get
        {
            lock (_gate)
                return !_stopped && Losses() is [] && _pulses.AreBothKnown;
        }
    }

    /// <summary>
    /// Why nobody knows where a head that still runs stands, whatever else is held against it, or none when somebody
    /// does. Health may name something worse.
    /// </summary>
    public HeadFault? LostPosition
    {
        get
        {
            lock (_gate)
                return _stopped ? null : Losses().FirstOrDefault();
        }
    }

    /// <summary>Whether nobody knows where a head that still runs stands.</summary>
    public bool IsPositionLost => LostPosition is not null;

    /// <summary>Whether the driver was stopped, which its health alone can't tell from a lockout.</summary>
    public bool IsStopped
    {
        get
        {
            lock (_gate)
                return _stopped;
        }
    }

    /// <summary>
    /// What both motors' pulses do now, as far as anyone can say. Read it again after each call to a motor, since a
    /// copy kept from before would hide a stop that failed.
    /// </summary>
    public PulsePair Pulses
    {
        get
        {
            lock (_gate)
                return _pulses;
        }
    }

    /// <summary>What this axis's pulse does, as far as anyone can say.</summary>
    public PulseState PulseOf(AimAxis axis) => Pulses.StateOf(axis);

    /// <summary>What stands against each motor's warmth now.</summary>
    public WarmthPair Warmth
    {
        get
        {
            lock (_gate)
                return _warmth;
        }
    }

    /// <summary>Keeps that the head stands steady here, which ends a lost position and no other fault.</summary>
    public void Settle(AimAngles aim)
    {
        lock (_gate)
        {
            _aim = aim;
            _hasSettled = true;
            _losses.Clear();
        }
    }

    /// <summary>
    /// Keeps that nobody knows where the head stands, until it settles again. Name each axis whose angle is to blame,
    /// or none when no angle is.
    /// </summary>
    public void LosePosition(params AimAxis[] atFault)
    {
        lock (_gate)
        {
            var added = atFault.Select(axis => new HeadFault(PartReason.PositionLost, axis)).Except(_losses).ToArray();

            // Two at once is neither motor's own fault, and neither is a loss with no angle to blame.
            if (added is [var one]) _losses.Add(one);
            else if (_losses.Count == 0) _losses.Add(new HeadFault(PartReason.PositionLost));
        }
    }

    /// <summary>Keeps that this motor's pulse was read back as off.</summary>
    public void KeepOff(AimAxis axis)
    {
        lock (_gate)
            _pulses = _pulses.With(axis, PulseState.Off);
    }

    /// <summary>Keeps that this motor was given a pulse.</summary>
    public void KeepDriving(AimAxis axis)
    {
        lock (_gate)
            _pulses = _pulses.With(axis, PulseState.Driving);
    }

    /// <summary>Keeps that a call to this motor threw, a fault only a new start clears.</summary>
    public void KeepFailedCall(AimAxis axis)
    {
        lock (_gate)
        {
            _pulses = _pulses.With(axis, PulseState.Unknown);
            KeepFailure(new HeadFault(PartReason.HardwareFault, axis));
        }
    }

    /// <summary>Keeps that the motors have stalled too often, which only a new driver forgets.</summary>
    public void LockOut()
    {
        lock (_gate)
            _lockedOut = true;
    }

    /// <summary>
    /// Keeps why each motor may not be used for its warmth now, or none for a motor that is cool. It takes the place of
    /// what was kept before.
    /// </summary>
    public void KeepWarmth(WarmthPair warmth)
    {
        lock (_gate)
            _warmth = warmth;
    }

    /// <summary>Keeps that the loop has just read both angles, which is not yet the end of its pass.</summary>
    public void FinishReads()
    {
        lock (_gate)
        {
            // The motors had no power while the loop stood still, so a pass alone doesn't say where the head is.
            if (HasStoodStill()) LosePosition();
            _lastPassAt = clock.GetTimestamp();
        }
    }

    /// <summary>Marks the driver stopped, for good.</summary>
    public void MarkStopped()
    {
        lock (_gate)
            _stopped = true;
    }

    /// <summary>Keeps this failure once, under the gate.</summary>
    private void KeepFailure(HeadFault failure)
    {
        if (!_failures.Contains(failure)) _failures.Add(failure);
    }

    /// <summary>Every cause for which nobody knows where the head stands, under the gate, or none.</summary>
    private IReadOnlyList<HeadFault> Losses() =>
        _losses.Count == 0 && HasStoodStill() ? [new HeadFault(PartReason.PositionLost)] : _losses;

    /// <summary>
    /// Whether the loop has read no angles for longer than the switch takes to open, under the gate. Before its first
    /// pass there is nothing to judge.
    /// </summary>
    private bool HasStoodStill() =>
        _lastPassAt is { } lastPassAt && clock.GetElapsedTime(lastPassAt) > limits.SupplyOpenTime;
}
