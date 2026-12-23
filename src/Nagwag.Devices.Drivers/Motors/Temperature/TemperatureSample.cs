using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;

namespace Nagwag.Devices.Drivers.Motors.Temperature;

/// <summary>
/// What both probes answered in one round, and when that round began on the driver's clock. It is as old as its start,
/// so its age is never understated.
/// </summary>
internal sealed record TemperatureSample(TemperatureReading Pan, TemperatureReading Tilt, long StartedAt);
