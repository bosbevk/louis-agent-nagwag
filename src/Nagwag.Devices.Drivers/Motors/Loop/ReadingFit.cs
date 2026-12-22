using Nagwag.Devices.Drivers.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Motors.Loop;

/// <summary>
/// Says whether one motor's reading may set its pulse, and at which angle. The angle chip's bus has no checksum, so one
/// wrong reading can pass as an angle, and a pulse set from it would swing the head there.
/// </summary>
internal sealed class ReadingFit(HeadLimits limits)
{
    /// <summary>
    /// Whether this reading can follow the one before it, given the angle the motor's pulse stands for, or none when it
    /// has no pulse. If so, the motor may be held at the angle given back.
    /// </summary>
    public bool TryFit(double readingDegrees, double lastDegrees, double? pulseDegrees, out double holdDegrees)
    {
        // A motor turns from its last reading towards its pulse, and one with no pulse stays where it is. In a turn two
        // good readings may lie far apart, so it is the way between that counts, not how close they are.
        double towards = pulseDegrees ?? lastDegrees;

        // The hold stays on that way. Past the end of its reach the head meets its post, and a hold there would press
        // on it with too small an error to count as a stall.
        holdDegrees = Math.Clamp(readingDegrees, Math.Min(lastDegrees, towards), Math.Max(lastDegrees, towards));

        return Math.Abs(readingDegrees - holdDegrees) <= limits.StallBandDegrees;
    }
}
