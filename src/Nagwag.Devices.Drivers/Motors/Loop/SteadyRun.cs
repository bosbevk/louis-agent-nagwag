using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Drivers.Motors.Hardware;

namespace Nagwag.Devices.Drivers.Motors.Loop;

/// <summary>
/// Says when the head stands steady, and where: once enough readings in a row have agreed on both axes for long
/// enough.
/// </summary>
internal sealed class SteadyRun(HeadLimits limits, TimeProvider clock)
{
    private int _readings;
    private long _beganAt;
    private long _lastAt;
    private Spread _pan;
    private Spread _tilt;

    /// <summary>
    /// Where the head settled, as the run of readings became steady, or none while it isn't. Later readings that agree
    /// don't move it.
    /// </summary>
    public Reading? Settled { get; private set; }

    /// <summary>
    /// Counts one pass's reading. One too far from the run's others, or too long after the last of them, begins a new
    /// run.
    /// </summary>
    public void Count(Reading reading)
    {
        long now = clock.GetTimestamp();
        if (ComesTooLate(now) || !Agrees(reading)) StartAgain();

        _lastAt = now;
        if (_readings == 0)
        {
            _beganAt = now;
            _pan = Spread.Of(reading.PanDegrees);
            _tilt = Spread.Of(reading.TiltDegrees);
        }

        _readings++;
        _pan = _pan.With(reading.PanDegrees);
        _tilt = _tilt.With(reading.TiltDegrees);

        // Taken once, as the run becomes steady. A head resting at 7.5 degrees would else flicker between two aims.
        bool isSteady = _readings >= limits.SteadyReadings &&
                        clock.GetElapsedTime(_beganAt, now) >= limits.SteadyTime;
        if (isSteady) Settled ??= reading;
    }

    /// <summary>Forgets the run, after a reading that didn't count or a pulse that changed.</summary>
    public void StartAgain()
    {
        _readings = 0;
        Settled = null;
    }

    /// <summary>
    /// Whether the run's last reading is so long ago that nobody can say what the head did since.
    /// </summary>
    private bool ComesTooLate(long now) =>
        _readings > 0 && clock.GetElapsedTime(_lastAt, now) > limits.LongestEdgeGap;

    /// <summary>Whether this reading keeps the whole run inside the band on both axes.</summary>
    private bool Agrees(Reading reading) =>
        _readings == 0 ||
        (_pan.With(reading.PanDegrees).Width <= limits.SteadyBandDegrees &&
         _tilt.With(reading.TiltDegrees).Width <= limits.SteadyBandDegrees);

    /// <summary>Both axes' angles from one pass, in degrees from home.</summary>
    internal sealed record Reading(double PanDegrees, double TiltDegrees)
    {
        /// <summary>The nearest whole degrees, a half going away from home.</summary>
        public AimAngles ToAim() => new(Whole(PanDegrees), Whole(TiltDegrees));

        /// <summary>One angle's nearest whole degree.</summary>
        private static int Whole(double degrees) => (int)Math.Round(degrees, MidpointRounding.AwayFromZero);
    }

    /// <summary>One axis's readings in a run, from the lowest to the highest.</summary>
    private readonly record struct Spread(double Lowest, double Highest)
    {
        /// <summary>How far apart they lie.</summary>
        public double Width => Highest - Lowest;

        /// <summary>A run's first reading.</summary>
        public static Spread Of(double degrees) => new(degrees, degrees);

        /// <summary>The same readings and this one.</summary>
        public Spread With(double degrees) => new(Math.Min(Lowest, degrees), Math.Max(Highest, degrees));
    }
}
