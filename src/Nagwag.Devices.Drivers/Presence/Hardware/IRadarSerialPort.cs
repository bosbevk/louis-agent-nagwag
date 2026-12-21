namespace Nagwag.Devices.Drivers.Presence.Hardware;

/// <summary>
/// The radar's serial port, as the presence sensor's driver reads it: each open gives a fresh link, so a link that
/// failed is thrown away and never used again.
/// </summary>
/// <remarks>
/// Factory: the driver's reader asks for a new link after every loss instead of mending the old one, so a port left
/// half-closed by a failure can't carry on into the next try.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface IRadarSerialPort
{
    /// <summary>Opens a new link to the radar, which the caller owns and disposes.</summary>
    Task<IRadarConnection> OpenAsync(CancellationToken cancellationToken);
}
