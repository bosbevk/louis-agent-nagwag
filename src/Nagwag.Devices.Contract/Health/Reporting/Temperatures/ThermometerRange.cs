namespace Nagwag.Devices.Contract.Health.Reporting.Temperatures;

/// <summary>
/// Which temperatures each thermometer can give at all. A number outside them is a fault, never a reading.
/// </summary>
public static class ThermometerRange
{
    // The Pi's chip. Its board is made for the cold down to here, and a number far too low would call a hot chip cool.
    private const double PiLowestCelsius = -20;
    private const double PiTooHighCelsius = 100;

    // An empty reading gives exactly this. No real count of the chip does: the two nearest are -0.108 and 0.43.
    private const double PiEmptyCelsius = 0;

    // The camera gives whole degrees, and one that can't say prints 0 or less. Above 127 no such chip can count.
    private const double CameraLowestCelsius = 1;
    private const double CameraHighestCelsius = 127;

    /// <summary>
    /// Whether this thermometer can give this number: the Pi's chip from -20 °C on and under 100, but never exactly 0,
    /// and the camera's from 1 °C to 127, both included.
    /// </summary>
    public static bool Includes(Thermometer of, double celsius) => of switch
    {
        Thermometer.PiChip => celsius is >= PiLowestCelsius and < PiTooHighCelsius and not PiEmptyCelsius,
        Thermometer.CameraChip => celsius is >= CameraLowestCelsius and <= CameraHighestCelsius,
        _ => false
    };
}
