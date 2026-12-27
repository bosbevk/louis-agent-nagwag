namespace Nagwag.Devices.Contract.Health.Reporting.Temperatures;

/// <summary>
/// Which temperatures each thermometer can give at all. A number outside them is a fault, never a reading.
/// </summary>
public static class ThermometerRange
{
    // The Pi's chip. A number far too low would call a hot chip cool.
    private const double PiLowestCelsius = 10;
    private const double PiTooHighCelsius = 100;

    /// <summary>Whether this thermometer can give this number: the Pi's chip from 10 °C on, and under 100.</summary>
    public static bool Includes(Thermometer of, double celsius) => of switch
    {
        Thermometer.PiChip => celsius is >= PiLowestCelsius and < PiTooHighCelsius,
        _ => false
    };
}
