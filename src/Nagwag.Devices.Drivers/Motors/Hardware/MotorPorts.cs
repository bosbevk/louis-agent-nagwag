using Nagwag.Devices.Drivers.Adc;
using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;

namespace Nagwag.Devices.Drivers.Motors.Hardware;

/// <summary>
/// The three ways to one motor: the pulse that moves it, the wire that says its angle and the probe that says how warm
/// it is. It owns none of them, so whoever made a port lets it go.
/// </summary>
public sealed record MotorPorts(IPulseOutput Pulse, IVoltageInput Angle, ITemperatureProbe Probe);
