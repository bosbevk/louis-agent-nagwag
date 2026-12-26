using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Service.Camera;

/// <summary>
/// What a real camera's driver is made with: the camera's hardware, the log its notes go to, and the device's clock.
/// It owns none of them: the service's container, which made the hardware, lets it go, never the driver.
/// </summary>
public sealed record CameraInputs(ICameraHardware Hardware, ICameraJournal Journal, TimeProvider Time);
