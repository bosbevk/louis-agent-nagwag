using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Watch;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Service.Camera;

/// <summary>
/// What a real camera's driver is made with: the camera's hardware, how warm the Pi's chip is, the switch of the
/// camera's power, the log its notes go to, and the device's clock. It owns none of them: the service's container,
/// which made the hardware, lets it go, never the driver.
/// </summary>
public sealed record CameraInputs(
    ICameraHardware Hardware,
    PiTemperatureReader Pi,
    ICameraPower Power,
    ICameraJournal Journal,
    TimeProvider Time)
{
    /// <summary>A watch over this heat of the camera's, for its driver to start and to end.</summary>
    public HeatWatch BuildWatch(CameraHeat heat) => new(heat, Pi, Power, Time);
}
