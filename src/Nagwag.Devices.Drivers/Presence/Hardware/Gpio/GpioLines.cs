using System.Device.Gpio;

namespace Nagwag.Devices.Drivers.Presence.Hardware.Gpio;

/// <summary>
/// The board's presence lines on its GPIO pins, sharing one controller. Each line's pin is opened with the chip's own
/// pull-up at its first read, so a cut wire reads high, and a read that fails throws and the next one tries again.
/// </summary>
/// <remarks>
/// Adapter, with lazy initialisation. The library's controller is fitted to the driver's own line, so the driver and
/// its tests never see the library. The controller is made at the first read, not when the lines are, because the
/// library picks its board's driver as the controller is made, and that fails on a machine that isn't the board.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class GpioLines : IDisposable
{
    private readonly Func<GpioController> _makeController;
    private readonly Lock _gate = new();
    private readonly HashSet<int> _given = [];
    private readonly HashSet<int> _open = [];
    private GpioController? _controller;
    private bool _disposed;

    /// <summary>Lines on the controller this makes, made at the first read.</summary>
    internal GpioLines(Func<GpioController> makeController) => _makeController = makeController;

    /// <summary>The lines on the board's own controller.</summary>
    public static GpioLines Create() => new(() => new GpioController());

    /// <summary>Gives the line on this pin, its BCM GPIO number, opening nothing yet.</summary>
    public ISensorLine TakeLine(int pin)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pin);
        lock (_gate)
        {
            // Two lines on one pin would each read the other's sensor.
            if (!_given.Add(pin)) throw new ArgumentException(null, nameof(pin));
        }

        return new GpioSensorLine(this, pin);
    }

    /// <summary>Reads whether this pin is high now, opening it first if it isn't yet.</summary>
    internal bool Read(int pin)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            // A controller that can't be made throws and stays unmade, so the next read makes it again.
            _controller ??= _makeController();
            OpenOnce(_controller, pin);
            return _controller.Read(pin) == PinValue.High;
        }
    }

    /// <summary>Lets the pins go, and the controller with its driver.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            // The controller closes every pin it opened, then disposes its driver.
            _controller?.Dispose();
        }
    }

    /// <summary>Opens the pin with the pull-up, the first time it opens without a throw.</summary>
    private void OpenOnce(GpioController controller, int pin)
    {
        if (_open.Contains(pin)) return;

        // The pull is set on every open, since the chip's pull can't be read back and a run before may have left any.
        // The library opens the pin, then sets its mode, which throws for a pin that can't take the pull-up; the
        // pin counts as open only once both are done, so a pin without its pull is never read.
        controller.OpenPin(pin, PinMode.InputPullUp);
        _open.Add(pin);
    }
}
