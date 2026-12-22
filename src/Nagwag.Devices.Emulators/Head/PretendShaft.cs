using Nagwag.Devices.Drivers.Motors.Hardware;

namespace Nagwag.Devices.Emulators.Head;

/// <summary>
/// The pretend motor's shaft: where it stands, and how it turns towards a pulse as the clock moves. It has no lock, so
/// its motor calls it one call at a time.
/// </summary>
internal sealed class PretendShaft(TimeProvider clock, MotorCalibration calibration, double restDegrees)
{
    /// <summary>How fast it turns: the maker's slowest, 60 degrees in 0.13 s with nothing on the shaft.</summary>
    private const double DegreesPerSecond = 60 / 0.13;

    private long _turnedAt = clock.GetTimestamp();
    private bool _frozen;
    private double _missDegrees;

    /// <summary>Where it stood when it last turned, in the head's degrees from home.</summary>
    public double Degrees { get; private set; } = restDegrees;

    /// <summary>
    /// Turns it as far as it got since the last look, no further than this pulse asks, and nowhere without one.
    /// </summary>
    public void Turn(PulseWidth? pulse)
    {
        long now = clock.GetTimestamp();
        double furthest = clock.GetElapsedTime(_turnedAt, now).TotalSeconds * DegreesPerSecond;
        _turnedAt = now;
        if (pulse is null || _frozen) return;

        double left = calibration.DegreesAt(pulse) + _missDegrees - Degrees;
        Degrees += Math.Clamp(left, -furthest, furthest);
    }

    /// <summary>Holds it where it stands, whatever its pulse asks.</summary>
    public void Freeze() => _frozen = true;

    /// <summary>Makes it come to rest this many degrees from its pulse's angle.</summary>
    public void LandOffBy(double degrees) => _missDegrees = degrees;

    /// <summary>Makes it follow its pulse as it should again.</summary>
    public void Mend()
    {
        _frozen = false;
        _missDegrees = 0;
    }
}
