namespace Nagwag.Devices.Drivers.Motors;

/// <summary>What the driver knows of one motor's pulse, from how its last call to the motor ended.</summary>
internal enum PulseState
{
    /// <summary>Nobody can say: no call has returned yet, or the last one threw.</summary>
    Unknown,

    /// <summary>The pulse was read back as off, so the motor is limp.</summary>
    Off,

    /// <summary>The motor has a pulse, and holds or turns.</summary>
    Driving
}
