namespace Nagwag.Devices.Drivers.Board.Heat;

/// <summary>
/// What is held of every temperature of the Pi's chip, stated in code, so no setting reaches it: how long a read may
/// take, and how old a number may get.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://www.raspberrypi.com/documentation/computers/raspberry-pi.html">Raspberry Pi: the chip slows itself down from 80 °C on, and its limit is 85 °C</seealso>
public static class PiTemperatureLimits
{
    /// <summary>How long a read may take. One that is still out by then has no number.</summary>
    public static TimeSpan ReadDeadline { get; } = TimeSpan.FromSeconds(2);

    /// <summary>How old the last number may get while no newer one comes, this age included.</summary>
    public static TimeSpan LongestAge { get; } = TimeSpan.FromSeconds(32);
}
