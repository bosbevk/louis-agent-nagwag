using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;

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
    private readonly Dictionary<AimAxis, PulseState> _pulses = new()
    {
        [AimAxis.Pan] = PulseState.Unknown,
        [AimAxis.Tilt] = PulseState.Unknown
    };

    private AimAngles _aim = AimAngles.Home;
    private bool _hasSettled;
    private bool _positionLost;
    private bool _callFailed;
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

    /// <summary>What this axis's pulse does, as far as anyone can say.</summary>
    public PulseState PulseOf(AimAxis axis)
    {
        lock (_gate)
            return _pulses[axis];
    }

    /// <summary>Whether both motors' pulses were read back as off.</summary>
    public bool AreBothOff
    {
        get
        {
            lock (_gate)
                return _pulses.Values.All(pulse => pulse is PulseState.Off);
        }
    }

    /// <summary>Whether each motor's pulse is known, off or on, since its last call came back well.</summary>
    public bool AreBothKnown
    {
        get
        {
            lock (_gate)
                return !_pulses.ContainsValue(PulseState.Unknown);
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
            _pulses[axis] = PulseState.Off;
    }

    /// <summary>Keeps that this motor was given a pulse.</summary>
    public void KeepDriving(AimAxis axis)
    {
        lock (_gate)
            _pulses[axis] = PulseState.Driving;
    }

    /// <summary>Keeps that a call to this motor threw, a fault only a new start clears.</summary>
    public void KeepFailedCall(AimAxis axis)
    {
        lock (_gate)
        {
            _pulses[axis] = PulseState.Unknown;
            _callFailed = true;
        }
    }

    /// <summary>Keeps that the loop has just finished a pass.</summary>
    public void FinishPass()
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
    /// The first reason the head may not turn, or none, under the gate. That it has never settled comes last, since a
    /// fault found on the way there says more.
    /// </summary>
    private PartReason? FirstReason() => (_stopped, _positionLost || HasStoodStill(), _callFailed, _hasSettled) switch
    {
        (true, _, _, _) => PartReason.ProtectionLockout,
        (_, true, _, _) => PartReason.PositionLost,
        (_, _, true, _) => PartReason.HardwareFault,
        (_, _, _, false) => PartReason.NoResponse,
        _ => null
    };

    /// <summary>
    /// Whether the loop has finished no pass for longer than the switch takes to open, under the gate. Before its first
    /// pass there is nothing to judge.
    /// </summary>
    private bool HasStoodStill() =>
        _lastPassAt is { } lastPassAt && clock.GetElapsedTime(lastPassAt) > limits.SupplyOpenTime;
}
