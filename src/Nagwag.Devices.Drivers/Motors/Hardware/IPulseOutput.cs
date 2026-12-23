namespace Nagwag.Devices.Drivers.Motors.Hardware;

/// <summary>
/// One motor's pulse: how long it is says where the motor stands, and with no pulse the motor is limp. Whoever holds it
/// can't tell what the pulse does after a call that throws.
/// </summary>
public interface IPulseOutput
{
    /// <summary>Sends this pulse from now on, starting it when none is running.</summary>
    void SendPulse(PulseWidth width);

    /// <summary>
    /// Stops the pulse, whoever started it, and comes back only once it has been read as off. With no pulse running it
    /// succeeds.
    /// </summary>
    void StopPulse();
}
