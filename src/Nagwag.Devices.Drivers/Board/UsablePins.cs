namespace Nagwag.Devices.Drivers.Board;

/// <summary>
/// The board's pins a part of ours may be wired to, by BCM GPIO number: 2 to 27. Pins 0 and 1 are kept for a HAT's
/// memory chip, and the rest aren't on the header.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public static class UsablePins
{
    private const int First = 2;
    private const int Last = 27;

    /// <summary>Whether a part of ours may be wired to this pin.</summary>
    public static bool Has(int pin) => pin is >= First and <= Last;
}
