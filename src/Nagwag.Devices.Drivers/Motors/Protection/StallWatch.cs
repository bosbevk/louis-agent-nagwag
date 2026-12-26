using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Drivers.Faults;
using Nagwag.Devices.Drivers.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Motors.Protection;

/// <summary>
/// Says when a motor has stalled, standing too far from the angle its pulse asks for, or pushing from one place, for
/// longer than a healthy one does, and when the two motors have stalled too often. A stalled motor draws the most it
/// can, and heats within seconds.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class StallWatch(HeadLimits limits, TimeProvider clock)
{
    private readonly FaultWindow _stalls = new(limits.StallWindow, limits.StallsToLockout, clock);
    private readonly Dictionary<AimAxis, Stretch> _offItsPulse = [];
    private readonly Dictionary<AimAxis, Push> _pushes = [];

    /// <summary>Whether the two motors together have stalled often enough to lock the head out.</summary>
    public bool AreTooMany => _stalls.IsFull;

    /// <summary>
    /// Whether a motor that stands here is too far from the angle its pulse asks for to be following it.
    /// </summary>
    public bool IsOff(double degrees, double askedDegrees) =>
        Math.Abs(degrees - askedDegrees) > limits.StallBandDegrees;

    /// <summary>
    /// Looks at where this axis's motor was read in this pass, and says whether it has now stalled, which counts one.
    /// Ask it in every pass, also of a motor with no pulse, and let go of one that has stalled.
    /// </summary>
    public bool HasStalled(AimAxis axis, double degrees, double? askedDegrees, bool isAboutToBeHeld)
    {
        double? offFrom = askedDegrees is { } asked && IsOff(degrees, asked) ? asked : null;

        // Both are kept in every pass, since one in which the motor follows its pulse, or moves, counts for them too.
        var off = TimeOff(axis, offFrom);
        var pushed = TimePushed(axis, degrees, offFrom is not null);
        if (offFrom is null) return false;

        // A hold would end the push of a motor that is stuck. One about to be held has therefore stalled as soon as it
        // stood here, pushing, for as long as a head must stand still to count as steady.
        var longestPush = isAboutToBeHeld ? limits.SteadyTime : limits.StallTime;
        if (off < limits.StallTime && pushed < longestPush) return false;

        // This push is counted now, so the next one begins with nothing.
        _pushes.Remove(axis);
        _stalls.Add(clock.GetTimestamp());
        return true;
    }

    /// <summary>
    /// How long this axis's motor has now been off the angle of one pulse without a break, or none when it is off none.
    /// </summary>
    private TimeSpan TimeOff(AimAxis axis, double? offFrom)
    {
        if (offFrom is not { } asked)
        {
            _offItsPulse.Remove(axis);
            return TimeSpan.Zero;
        }

        // A new pulse asks something new, so the motor gets its whole time to follow that one.
        if (!_offItsPulse.TryGetValue(axis, out var stretch) || !stretch.AskedDegrees.Equals(asked))
            _offItsPulse[axis] = stretch = new Stretch(asked, clock.GetTimestamp());

        return clock.GetElapsedTime(stretch.Since);
    }

    /// <summary>
    /// How long this axis's motor has now pushed from this one place, over as many pulses as that took. Only a motor
    /// that moves begins again, so a hold in between ends nothing.
    /// </summary>
    private TimeSpan TimePushed(AimAxis axis, double degrees, bool isOff)
    {
        long now = clock.GetTimestamp();
        if (!_pushes.TryGetValue(axis, out var push) || Math.Abs(degrees - push.Degrees) > limits.SteadyBandDegrees)
            push = new Push(degrees, TimeSpan.Zero, null);

        // Only the time between two passes that both read it off its pulse is known to be a push.
        var pushed = isOff && push.LastOffAt is { } last ? push.For + clock.GetElapsedTime(last, now) : push.For;
        _pushes[axis] = new Push(push.Degrees, pushed, isOff ? now : null);
        return pushed;
    }

    /// <summary>A motor that is off the angle one pulse asks for, and since when.</summary>
    private sealed record Stretch(double AskedDegrees, long Since);

    /// <summary>
    /// Where a motor stands, for how long it has pushed from there in all, and when it was last read off its pulse, or
    /// none when it wasn't in the pass before.
    /// </summary>
    private sealed record Push(double Degrees, TimeSpan For, long? LastOffAt);
}
