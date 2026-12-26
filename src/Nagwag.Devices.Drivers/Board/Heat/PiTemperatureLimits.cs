namespace Nagwag.Devices.Drivers.Board.Heat;

/// <summary>
/// What is held of every temperature of the Pi's chip, stated in code, so no setting reaches it: which numbers it can
/// have, how long a read may take, and how old a number may get.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://www.raspberrypi.com/documentation/computers/raspberry-pi.html">Raspberry Pi: the chip slows itself down from 80 °C on, and its limit is 85 °C</seealso>
public static class PiTemperatureLimits
{
    // A number outside these is a fault of the thermometer's, and one far too low would call a hot chip cool.
    private const double LowestCelsius = 10;
    private const double TooHighCelsius = 100;

    /// <summary>How long a read may take. One that is still out by then has no number.</summary>
    public static TimeSpan ReadDeadline { get; } = TimeSpan.FromSeconds(2);

    /// <summary>How old the last number may get while no newer one comes, this age included.</summary>
    public static TimeSpan LongestAge { get; } = TimeSpan.FromSeconds(32);

    /// <summary>Whether a running Pi's chip can be this warm: from 10 °C on, and under 100.</summary>
    public static bool IsPossible(double celsius) => celsius is >= LowestCelsius and < TooHighCelsius;
}
