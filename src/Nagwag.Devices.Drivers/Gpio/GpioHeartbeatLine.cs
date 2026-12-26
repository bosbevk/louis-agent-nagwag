using System.Device.Gpio;
using System.Diagnostics;
using Nagwag.Devices.Drivers.Board;
using Nagwag.Devices.Drivers.Motors.Hardware.Supply;

namespace Nagwag.Devices.Drivers.Gpio;

/// <summary>
/// The heartbeat of the switch in the motors' supply, on one of the board's pins. Each edge is one whole tap, long
/// enough for the switch to see, and none is made while the board's main SPI bus may hold the pin too.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class GpioHeartbeatLine : IHeartbeatLine
{
    /// <summary>How long the pin keeps each level at least, so the switch can't miss it.</summary>
    private static readonly TimeSpan ShortestTapLevel = TimeSpan.FromMicroseconds(10);

    private readonly Action<PinValue> _setLevel;
    private readonly int _pin;
    private readonly SpiChipSelects _spi;
    private bool _restsLow;

    /// <summary>
    /// The heartbeat on this one of the board's pins, its BCM GPIO number, which it takes for itself, given the pins
    /// SPI holds.
    /// </summary>
    public GpioHeartbeatLine(GpioLines pins, int pin, SpiChipSelects spi)
    {
        _setLevel = pins.TakeOutput(pin);
        _pin = pin;
        _spi = spi;
    }

    /// <inheritdoc />
    public void MakeEdge()
    {
        // The main SPI bus would tap the switch by itself, so the pin isn't even opened unless that bus leaves it free.
        if (!_spi.LeavesFree(_pin)) throw new InvalidOperationException();

        // Before the first tap, and after one that failed, nobody knows that the pin has been low for long enough.
        if (!_restsLow) Keep(PinValue.Low);

        // The tap counts only once both its writes are done.
        _restsLow = false;
        Keep(PinValue.High);
        Keep(PinValue.Low);
        _restsLow = true;
    }

    /// <summary>Sets the pin to this level, and comes back once it has had it for long enough.</summary>
    private void Keep(PinValue level)
    {
        _setLevel(level);

        // A sleep takes a millisecond at the very least, so the thread goes round instead.
        long since = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(since) < ShortestTapLevel) Thread.SpinWait(1);
    }
}
