using Nagwag.Devices.Drivers.Presence.Hardware;

namespace Nagwag.Devices.Drivers.Gpio;

/// <summary>One of the board's presence lines, read on the pin it was given through the lines it shares.</summary>
internal sealed class GpioSensorLine(GpioLines lines, int pin) : ISensorLine
{
    /// <summary>Reads whether the line's pin is high now.</summary>
    public bool Read() => lines.Read(pin);
}
