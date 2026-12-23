using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Temperature;

namespace Nagwag.Devices.Drivers.Motors;

/// <summary>
/// What the head's driver holds: where the head last stood still, what each motor's pulse does, and every reason it
/// may not turn. Its health is the first of those reasons.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class HeadState(HeadLimits limits, TimeProvider clock)
{
    private readonly Lock _gate = new();

    // A program that died may have left a pulse running, so neither motor is off until a stop has said so.
    private PulsePair _pulses = PulsePair.Unknown;

    private WarmthPair _warmth = WarmthPair.Unread;
    private AimAngles _aim = AimAngles.Home;
    private bool _hasSettled;
    private bool _positionLost;
    private bool _lockedOut;
    private bool _callFailed;
    private bool _supplyFailed;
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
    public PartHealth CheckPosition()
    {
        lock (_gate)
        {
            return FirstReason() is { } reason
                ? new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, reason)
                : PartHealth.Ok(DevicePart.HeadPosition);
        }
    }

    /// <summary>How the head's position and the motors' supply are now, both at one moment.</summary>
    public IReadOnlyList<PartHealth> CheckHealth()
    {
        lock (_gate)
        {
            var supply = _supplyFailed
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
            _supplyFailed = true;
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
                return !_stopped && !IsLost() && _pulses.AreBothKnown;
        }
    }

    /// <summary>
    /// Whether nobody knows where a head that still runs stands, whatever else is held against it. Health may name
    /// something worse.
    /// </summary>
    public bool IsPositionLost
    {
        get
        {
            lock (_gate)
                return !_stopped && IsLost();
        }
    }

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
            _positionLost = false;
        }
    }

    /// <summary>Keeps that nobody knows where the head stands, until it settles again.</summary>
    public void LosePosition()
    {
        lock (_gate)
            _positionLost = true;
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
            _callFailed = true;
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
    public void KeepWarmth(PartReason? pan, PartReason? tilt)
    {
        // Both at once, so nobody sees one motor's old answer beside the other's new one.
        lock (_gate)
            _warmth = new WarmthPair(pan, tilt);
    }

    /// <summary>Keeps that the loop has just read both angles, which is not yet the end of its pass.</summary>
    public void FinishReads()
    {
        lock (_gate)
        {
            // The motors had no power while the loop stood still, so a pass alone doesn't say where the head is.
            if (HasStoodStill()) _positionLost = true;
            _lastPassAt = clock.GetTimestamp();
        }
    }

    /// <summary>Marks the driver stopped, for good.</summary>
    public void MarkStopped()
    {
        lock (_gate)
            _stopped = true;
    }

    /// <summary>
    /// The first reason the head may not turn, or none, under the gate. What only a new start ends comes before what
    /// can end by itself, so health never sounds milder than it is.
    /// </summary>
    private PartReason? FirstReason() => this switch
    {
        { _stopped: true } or { _lockedOut: true } => PartReason.ProtectionLockout,
        { _callFailed: true } or { _supplyFailed: true } => PartReason.HardwareFault,
        _ when IsLost() => PartReason.PositionLost,
        { _warmth.First: { } warmth } => warmth,

        // Last, since a fault found on the way there says more.
        { _hasSettled: false } => PartReason.NoResponse,
        _ => null
    };

    /// <summary>Whether nobody knows where the head stands, under the gate.</summary>
    private bool IsLost() => _positionLost || HasStoodStill();

    /// <summary>
    /// Whether the loop has read no angles for longer than the switch takes to open, under the gate. Before its first
    /// pass there is nothing to judge.
    /// </summary>
    private bool HasStoodStill() =>
        _lastPassAt is { } lastPassAt && clock.GetElapsedTime(lastPassAt) > limits.SupplyOpenTime;
}
