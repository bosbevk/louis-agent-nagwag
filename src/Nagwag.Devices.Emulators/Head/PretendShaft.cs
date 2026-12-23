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
    private long _pulsedAt = clock.GetTimestamp();
    private TimeSpan _startsLateBy;
    private bool _frozen;
    private bool _isHeldByHand;
    private double _sagDegreesPerSecond;
    private double _missDegrees;
    private double _driftDegrees;
    private double? _jamDegrees;
    private PretendSupplySwitch? _supply;

    /// <summary>Where it stood when it last turned, in the head's degrees from home.</summary>
    public double Degrees { get; private set; } = restDegrees;

    /// <summary>
    /// Turns it as far as it got since the last look, no further than this pulse asks. Without one it goes nowhere,
    /// unless it sags.
    /// </summary>
    public void Turn(PulseWidth? pulse)
    {
        long now = clock.GetTimestamp();
        var sinceTheLastLook = clock.GetElapsedTime(_turnedAt, now);
        var sinceItStarted = clock.GetElapsedTime(_pulsedAt, now) - _startsLateBy;
        var powered = _supply?.PoweredBetween(_turnedAt, now) ?? sinceTheLastLook;
        _turnedAt = now;
        if (_isHeldByHand) return;

        // Without a pulse it is limp, and without power too, whatever its pulse.
        var limp = pulse is null ? sinceTheLastLook : sinceTheLastLook - powered;
        Degrees += _sagDegreesPerSecond * limp.TotalSeconds;
        if (pulse is null || _frozen || sinceItStarted < TimeSpan.Zero) return;

        // It has turned for as long as it had power since the last look, or only since it started, when that was less.
        double furthest = Math.Min(powered.TotalSeconds, sinceItStarted.TotalSeconds) * DegreesPerSecond;
        double left = (_jamDegrees ?? calibration.DegreesAt(pulse) + _missDegrees) - Degrees;
        Degrees += Math.Clamp(left, -furthest, furthest);
    }

    /// <summary>
    /// Notes that its pulse was set just now, which a slow starter waits after, and drifts when that is a new one.
    /// </summary>
    public void TakeAPulse(bool isNew)
    {
        _pulsedAt = clock.GetTimestamp();
        if (isNew) _missDegrees += _driftDegrees;
    }

    /// <summary>Lets it follow its pulse only while this switch gives it power.</summary>
    public void TakePowerFrom(PretendSupplySwitch supply) => _supply = supply;

    /// <summary>Holds it where it stands, whatever its pulse asks.</summary>
    public void Freeze() => _frozen = true;

    /// <summary>Makes it come to rest this many degrees from its pulse's angle.</summary>
    public void LandOffBy(double degrees) => _missDegrees = degrees;

    /// <summary>Makes it come to rest this much further from its pulse's angle at each new pulse.</summary>
    public void DriftBy(double degrees) => _driftDegrees = degrees;

    /// <summary>Makes it come to a stop at this angle, whichever pulse it has.</summary>
    public void JamAt(double degrees) => _jamDegrees = degrees;

    /// <summary>Puts it at this angle and keeps it there, whichever pulse it has, or none.</summary>
    public void TurnByHandTo(double degrees) => (Degrees, _isHeldByHand) = (degrees, true);

    /// <summary>Makes it turn by itself, this many degrees a second, while it has no pulse.</summary>
    public void SagWhenLimpBy(double degreesPerSecond) => _sagDegreesPerSecond = degreesPerSecond;

    /// <summary>Makes it wait this long after each new pulse before it turns.</summary>
    public void StartLateBy(TimeSpan delay) => _startsLateBy = delay;

    /// <summary>Makes it follow its pulse as it should again.</summary>
    public void Mend()
    {
        _frozen = _isHeldByHand = false;
        _missDegrees = _driftDegrees = _sagDegreesPerSecond = 0;
        _jamDegrees = null;
        _startsLateBy = TimeSpan.Zero;
    }
}
