namespace Nagwag.Devices.Drivers.Motors.Hardware.Supply;

/// <summary>
/// The wire that tells the switch in the motors' supply that the head's driver is still at work. The switch opens by
/// itself once the edges on it stop.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface IHeartbeatLine
{
    /// <summary>Makes one edge: one call, one rising edge on the wire. It throws when it can't.</summary>
    void MakeEdge();
}
