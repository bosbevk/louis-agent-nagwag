namespace Nagwag.Devices.Drivers.Motors.Hardware.Supply;

/// <summary>
/// The wire that says whether the motors have their power, behind the switch in their supply. A look that can't be made
/// throws, so a wire that can't be read is never taken for power.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface ISupplySense
{
    /// <summary>Whether the motors' power is there now. It throws when it can't tell.</summary>
    bool IsPowerOn();
}
