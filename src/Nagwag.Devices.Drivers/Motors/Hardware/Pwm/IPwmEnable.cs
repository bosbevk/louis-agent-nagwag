namespace Nagwag.Devices.Drivers.Motors.Hardware.Pwm;

/// <summary>
/// The switch the kernel keeps for one pulse: whether it is on, and turning it off. Turning it on is the library's.
/// </summary>
internal interface IPwmEnable
{
    /// <summary>
    /// Whether the kernel last ordered the pulse on, which isn't what the pin does. It makes the channel ready first
    /// when it isn't there yet, and throws when it can't tell.
    /// </summary>
    bool IsOn();

    /// <summary>Orders the pulse off. Only the next <see cref="IsOn" /> says whether it went.</summary>
    void TurnOff();
}
