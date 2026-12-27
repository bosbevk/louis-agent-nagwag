using System.Device.Gpio;
using Nagwag.Devices.Drivers.Board;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Stopping;

namespace Nagwag.Devices.Drivers.Gpio;

/// <summary>
/// The one owner of the board's GPIO pins, for the sensors' lines and the wires of the motors' switch. Each pin is
/// given once and opened at its first use, and a use that fails throws and the next one tries again.
/// </summary>
/// <remarks>
/// Adapter, with lazy initialisation. The library's controller is fitted to the drivers' own ports, so the drivers and
/// their tests never see the library. The controller is made at the first use, not when the lines are, because the
/// library picks its board's driver as the controller is made, and that fails on a machine that isn't the board.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class GpioLines : ISensorLines
{
    /// <summary>The level an output opens with, and is left at when the pins are let go.</summary>
    private static readonly PinValue RestingLevel = PinValue.Low;

    private readonly Func<GpioController> _makeController;
    private readonly TimeSpan _longestLettingGo;
    private readonly Lock _gate = new();
    private readonly Dictionary<int, PinMode> _given = [];
    private readonly HashSet<int> _open = [];

    // The reads and writes under way, and one more for as long as the pins aren't let go.
    private readonly CountdownEvent _underWay = new(1);
    private GpioController? _controller;
    private bool _disposed;

    /// <summary>Lines on the controller this makes, made at the first use.</summary>
    internal GpioLines(Func<GpioController> makeController) : this(makeController, BoundedRelease.Longest)
    {
    }

    /// <summary>The same, and letting them go waits this long at most.</summary>
    internal GpioLines(Func<GpioController> makeController, TimeSpan longestLettingGo)
    {
        _makeController = makeController;
        _longestLettingGo = longestLettingGo;
    }

    /// <summary>How long letting the pins go is waited for, unless the one who makes the lines gives another.</summary>
    public static TimeSpan DefaultLongestRelease => BoundedRelease.Longest;

    /// <summary>The lines on the board's own controller.</summary>
    public static GpioLines Create() => new(() => new GpioController());

    /// <summary>The same, and letting them go waits this long at most.</summary>
    public static GpioLines Create(TimeSpan longestLettingGo) => new(() => new GpioController(), longestLettingGo);

    /// <inheritdoc />
    public ISensorLine TakeLine(int pin)
    {
        // A cut wire then reads high, as somebody there, and never as an empty room.
        TakeInput(pin, LinePull.Up);
        return new GpioSensorLine(this, pin);
    }

    /// <summary>Takes this pin, its BCM GPIO number, as an input with this pull, opening nothing yet.</summary>
    internal void TakeInput(int pin, LinePull pull) =>
        Take(pin, pull is LinePull.Up ? PinMode.InputPullUp : PinMode.InputPullDown);

    /// <summary>
    /// Takes this pin, its BCM GPIO number, as an output that opens low, opening nothing yet. What comes back is the
    /// only way to set its level.
    /// </summary>
    internal Action<PinValue> TakeOutput(int pin)
    {
        Take(pin, PinMode.Output);
        return level => Write(pin, level);
    }

    /// <summary>Sets this output to this level, opening it first if it isn't yet.</summary>
    private void Write(int pin, PinValue level)
    {
        BeginCall();
        try
        {
            ControllerFor(pin).Write(pin, level);
        }
        finally
        {
            _underWay.Signal();
        }
    }

    /// <summary>Reads whether this pin is high now, opening it first if it isn't yet.</summary>
    internal bool Read(int pin)
    {
        BeginCall();
        try
        {
            return ControllerFor(pin).Read(pin) == PinValue.High;
        }
        finally
        {
            _underWay.Signal();
        }
    }

    /// <summary>
    /// Lets the pins go, and the controller with its driver. A call that hangs holds this up only for a while, and the
    /// rest of the letting go then follows as soon as it ends.
    /// </summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, true)) return;

        _underWay.Signal();
        BoundedRelease.Run(LetGo, _longestLettingGo);
    }

    /// <summary>Gives this pin away, once and to one owner.</summary>
    private void Take(int pin, PinMode mode)
    {
        if (!UsablePins.Has(pin)) throw new ArgumentOutOfRangeException(nameof(pin), pin, null);
        lock (_gate)
        {
            // Two owners of one pin would each read or write the other's wire.
            if (!_given.TryAdd(pin, mode)) throw new ArgumentException(null, nameof(pin));
        }
    }

    /// <summary>Counts a read or a write in, so the controller isn't let go under it.</summary>
    private void BeginCall()
    {
        // Nothing is counted in any more once the last call has ended and the pins are let go.
        ObjectDisposedException.ThrowIf(!_underWay.TryAddCount(), this);
    }

    /// <summary>
    /// The controller, with this pin open on it. The read or write itself is its caller's, outside the lock.
    /// </summary>
    private GpioController ControllerFor(int pin)
    {
        lock (_gate)
        {
            // While a call that hangs keeps the letting go waiting, the count still takes new ones: refuse them here.
            ObjectDisposedException.ThrowIf(_disposed, this);

            // A controller that can't be made throws and stays unmade, so the next use makes it again.
            _controller ??= _makeController();
            OpenOnce(_controller, pin);
            return _controller;
        }
    }

    /// <summary>Opens the pin the way it was taken, the first time it opens without a throw.</summary>
    private void OpenOnce(GpioController controller, int pin)
    {
        if (_open.Contains(pin)) return;

        // The pull is set on every open, since the chip's pull can't be read back and a run before may have left any.
        // The library opens the pin, then sets its mode, which throws for a pin that can't take its pull; the
        // pin counts as open only once both are done, so a pin without its pull is never read. An output is told low
        // before it is made one, so its wire never jumps high.
        var mode = _given[pin];
        if (mode is PinMode.Output) controller.OpenPin(pin, mode, RestingLevel);
        else controller.OpenPin(pin, mode);
        _open.Add(pin);
    }

    /// <summary>Lets the controller go, once no read or write is under way any more.</summary>
    private void LetGo()
    {
        _underWay.Wait();

        // The controller closes every pin it opened, then disposes its driver, even when a write below fails.
        using var controller = _controller;

        // Closing a pin leaves it at its level, so a tap that was cut in two would leave its wire high. A pin that was
        // never opened may be somebody else's, so it isn't touched.
        foreach (int pin in OpenOutputs()) controller?.Write(pin, RestingLevel);
    }

    /// <summary>The outputs that were really opened.</summary>
    private int[] OpenOutputs()
    {
        // A pin can still be taken while the pins are let go, so the list is read under the lock.
        lock (_gate) return [.. _open.Where(pin => _given[pin] is PinMode.Output)];
    }
}
