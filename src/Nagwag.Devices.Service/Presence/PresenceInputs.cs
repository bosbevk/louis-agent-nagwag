using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Notes;

namespace Nagwag.Devices.Service.Presence;

/// <summary>
/// What a real presence driver is made with: the heat sensor's line, the radar's output line and serial port, the log
/// its notes go to, and the device's clock.
/// </summary>
public sealed record PresenceInputs(
    ISensorLine HeatSensorLine,
    ISensorLine RadarOutLine,
    IRadarSerialPort RadarPort,
    IPresenceJournal Journal,
    TimeProvider Time);
