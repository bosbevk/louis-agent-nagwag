using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Service.Camera;

/// <summary>
/// What a real camera's driver is made with: the camera's hardware, the log its notes go to, and the device's clock.
/// </summary>
public sealed record CameraInputs(ICameraHardware Hardware, ICameraJournal Journal, TimeProvider Time);
