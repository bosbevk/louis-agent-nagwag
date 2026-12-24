using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Drivers.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Motors.Loop;

/// <summary>
/// Says whether a motor may be held at one reading. The angle chip's bus has no checksum, so one wrong reading can pass
/// as an angle, and a pulse set from it would swing the head there.
/// </summary>
internal sealed class ReadingFit(HeadLimits limits)
{
    /// <summary>
    /// Whether this axis's motor can have got to this reading from the one before it, under a pulse that stands for
    /// this angle, and may be held there.
    /// </summary>
    public bool Fits(AimAxis axis, double readingDegrees, double lastDegrees, double pulseDegrees)
    {
        // A motor turns from its last reading towards its pulse. In a turn two good readings may lie far apart, so it
        // is the way between that counts, not how close they are.
        double nearest = Math.Clamp(readingDegrees, Math.Min(lastDegrees, pulseDegrees),
            Math.Max(lastDegrees, pulseDegrees));

        return Math.Abs(readingDegrees - nearest) <= limits.StallBandDegrees && IsWithinReach(axis, readingDegrees);
    }

    /// <summary>
    /// Whether this axis may be held here: in its reach, or no more past it than steady readings differ.
    /// </summary>
    private bool IsWithinReach(AimAxis axis, double degrees)
    {
        // Counted from the reach and never from the last reading, or several holds in a row could walk the head out to
        // its post, where it would press with too small an error to count as a stall.
        var reach = limits.Reach.For(axis);

        return degrees >= reach.MinDegrees - limits.SteadyBandDegrees &&
               degrees <= reach.MaxDegrees + limits.SteadyBandDegrees;
    }
}
