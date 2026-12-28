using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Notes;

namespace Nagwag.Devices.Service.Presence;

/// <summary>
/// What a real presence driver is made with: the heat sensor's line, the radar's output line and serial port, the
/// limits it keeps to, the log its notes go to, and the device's clock. It owns none of them: the set that gave the two
/// lines lets them go, and the driver closes each link it opens on the serial port.
/// </summary>
public sealed record PresenceInputs(
    ISensorLine HeatSensorLine,
    ISensorLine RadarOutLine,
    IRadarSerialPort RadarPort,
    PresenceLimits Limits,
    IPresenceJournal Journal,
    TimeProvider Time);
