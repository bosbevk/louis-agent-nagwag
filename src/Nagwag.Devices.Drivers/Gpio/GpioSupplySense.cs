using Nagwag.Devices.Drivers.Motors.Hardware.Supply;

namespace Nagwag.Devices.Drivers.Gpio;

/// <summary>
/// The wire that says whether the motors have their power, on one of the board's pins. It is pulled down, so a cut wire
/// reads as no power.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class GpioSupplySense : ISupplySense
{
    private readonly GpioLines _pins;
    private readonly int _pin;

    /// <summary>The wire on this one of the board's pins, its BCM GPIO number, which it takes for itself.</summary>
    public GpioSupplySense(GpioLines pins, int pin)
    {
        pins.TakeInput(pin, LinePull.Down);
        _pins = pins;
        _pin = pin;
    }

    /// <inheritdoc />
    public bool IsPowerOn() => _pins.Read(_pin);
}
