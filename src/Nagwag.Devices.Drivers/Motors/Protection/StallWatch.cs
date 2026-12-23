using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Drivers.Faults;
using Nagwag.Devices.Drivers.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Motors.Protection;

/// <summary>
/// Says when a motor has stalled, standing too far from the angle its pulse asks for, without a break, for longer than
/// a healthy one takes to get there, and when the two motors have stalled too often. A stalled motor draws the most it
/// can, and heats within seconds.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class StallWatch(HeadLimits limits, TimeProvider clock)
{
    private readonly FaultWindow _stalls = new(limits.StallWindow, limits.StallsToLockout, clock);
    private readonly Dictionary<AimAxis, Stretch> _offItsPulse = [];

    /// <summary>Whether the two motors together have stalled often enough to lock the head out.</summary>
    public bool AreTooMany => _stalls.IsFull;

    /// <summary>
    /// Whether a motor that stands here is too far from the angle its pulse asks for to be following it.
    /// </summary>
    public bool IsOff(double degrees, double askedDegrees) =>
        Math.Abs(degrees - askedDegrees) > limits.StallBandDegrees;

    /// <summary>
    /// Looks at where this axis's motor was read in this pass, and says whether it has now stalled, which counts one.
    /// Let go of it then, since with no pulse, and so no angle asked, it can't stall again.
    /// </summary>
    public bool HasStalled(AimAxis axis, double degrees, double? askedDegrees)
    {
        if (askedDegrees is not { } asked || !IsOff(degrees, asked))
        {
            _offItsPulse.Remove(axis);
            return false;
        }

        // A new pulse asks something new, so the motor gets its whole time to follow that one.
        if (!_offItsPulse.TryGetValue(axis, out var stretch) || !stretch.AskedDegrees.Equals(asked))
            _offItsPulse[axis] = stretch = new Stretch(asked, clock.GetTimestamp());

        if (clock.GetElapsedTime(stretch.Since) < limits.StallTime) return false;

        _stalls.Add(clock.GetTimestamp());
        return true;
    }

    /// <summary>A motor that is off the angle one pulse asks for, and since when.</summary>
    private sealed record Stretch(double AskedDegrees, long Since);
}
