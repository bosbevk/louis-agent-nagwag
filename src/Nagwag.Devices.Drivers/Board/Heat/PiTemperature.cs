namespace Nagwag.Devices.Drivers.Board.Heat;

/// <summary>
/// How warm the Pi's chip was, and when that read began on the steady clock. It is as old as its start, so its age is
/// never understated.
/// </summary>
public sealed record PiTemperature(double Celsius, long ReadBeganAt)
{
    /// <summary>How old it is now, by the clock it was read on.</summary>
    public TimeSpan AgeOn(TimeProvider clock) => clock.GetElapsedTime(ReadBeganAt);
}
