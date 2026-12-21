namespace Nagwag.Devices.Drivers.Presence.Hardware;

/// <summary>
/// One output line of the presence sensor, the heat sensor's or the radar's, read as it is now. A read that can't be
/// made throws, so a line that can't be read is never taken for one that is low.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface ISensorLine
{
    /// <summary>Reads whether the line is high now.</summary>
    bool Read();
}
