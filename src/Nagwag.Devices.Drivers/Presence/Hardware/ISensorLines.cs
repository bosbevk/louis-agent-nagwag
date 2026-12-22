namespace Nagwag.Devices.Drivers.Presence.Hardware;

/// <summary>
/// The board's presence lines as a set: it hands out the line on each pin and lets every pin go when it is disposed.
/// A pin is given once, and a line read after the set is gone throws.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface ISensorLines : IDisposable
{
    /// <summary>Gives the line on this pin, its BCM GPIO number, opening nothing yet.</summary>
    ISensorLine TakeLine(int pin);
}
