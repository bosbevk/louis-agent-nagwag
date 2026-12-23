using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Motors.Temperature;

namespace Nagwag.Devices.Drivers.Motors;

/// <summary>
/// What the head's driver holds: where the head last stood still, what each motor's pulse does, and every reason it
/// may not turn. Its health is the first of those reasons, with a lost position beside a worse one.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class HeadState(HeadLimits limits, TimeProvider clock)
{
    /// <summary>What a failed supply is held as. Every other failure is one motor's own and names it.</summary>
    private static readonly HeadFault SupplysFault = new(PartReason.HardwareFault);

    private readonly Lock _gate = new();

    // A program that died may have left a pulse running, so neither motor is off until a stop has said so.
    private PulsePair _pulses = PulsePair.Unknown;

    // It has no lock of its own, so it is only ever asked or told under the gate.
    private readonly PositionLosses _losses = new(limits, clock);

    // What only a new start ends, each once and in the order it came.
    private readonly List<HeadFault> _failures = [];

    private WarmthPair _warmth = WarmthPair.Awaited;
    private AimAngles _aim = AimAngles.Home;
    private bool _hasSettled;
    private bool _lockedOut;
    private bool _stopped;
    private bool _isSupplyProven;

    /// <summary>Where the head last stood still, in whole degrees, and home until it first has.</summary>
    public AimAngles Aim
    {
        get
        {
            lock (_gate)
                return _aim;
        }
    }

    /// <summary>
    /// How the head's position is now, with the first reason held against it. A lost position is said beside a worse
    /// one.
    /// </summary>
    public PartHealth CheckPosition()
    {
        lock (_gate)
        {
            if (FirstFault is not { } fault) return PartHealth.Ok(DevicePart.HeadPosition);

            // The losses are asked and not the loop's own question, so a stopped head says its loss too.
            bool isLossHidden = fault.Reason is not PartReason.PositionLost && _losses.All is not [];
            return new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, fault.Reason,
                isLossHidden ? PartReason.PositionLost : null);
        }
    }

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
                    _ when _losses.All is [var loss, ..] => loss,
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
                IReadOnlyList<HeadFault> losses = _stopped ? [] : _losses.All;
                HeadFault[] lockout = _lockedOut ? [new HeadFault(PartReason.ProtectionLockout)] : [];
                return [.. losses, .. lockout, .. _failures, .. _warmth.Faults];
            }
        }
    }

    /// <summary>How the head's position and the motors' supply are now, both at one moment.</summary>
    public IReadOnlyList<PartHealth> CheckHealth()
    {
        lock (_gate)
            return [CheckPosition(), CheckSupply()];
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

    /// <summary>Keeps that the switch in the motors' supply has passed its check.</summary>
    public void KeepProvenSupply()
    {
        lock (_gate)
            _isSupplyProven = true;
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
                return !_stopped && _losses.All is [] && _pulses.AreBothKnown;
        }
    }

    /// <summary>
    /// Why nobody knows where a head that still runs stands, whatever else is held against it, or none when somebody
    /// does. Health may name something worse first.
    /// </summary>
    public HeadFault? LostPosition
    {
        get
        {
            lock (_gate)
                return _stopped ? null : _losses.All.FirstOrDefault();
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
            _losses.Keep(atFault);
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
            _losses.FinishReads();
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

    /// <summary>
    /// How the motors' supply is now, under the gate: ok only once its switch has passed its check, and while the loop
    /// goes on looking.
    /// </summary>
    private PartHealth CheckSupply()
    {
        PartReason? reason = this switch
        {
            _ when _failures.Contains(SupplysFault) => PartReason.HardwareFault,
            { _stopped: true } => PartReason.ProtectionLockout,
            { _isSupplyProven: false } => PartReason.NoResponse,
            _ when _losses.HasStoodStill => PartReason.NoResponse,
            _ => null
        };

        return reason is { } why
            ? new PartHealth(DevicePart.ServoSupply, PartCondition.Unavailable, why)
            : PartHealth.Ok(DevicePart.ServoSupply);
    }
}
