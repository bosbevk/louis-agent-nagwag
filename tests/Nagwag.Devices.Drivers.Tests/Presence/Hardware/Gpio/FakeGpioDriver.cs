using System.Device.Gpio;

namespace Nagwag.Devices.Drivers.Tests.Presence.Hardware.Gpio;

/// <summary>
/// A GPIO driver with no board beneath it, for the library's real controller to sit on. It notes each pin opened, each
/// mode set, each pin closed and its own disposal, holds each pin's level as a test sets it, and fails an open or a
/// read when a test asks.
/// </summary>
internal sealed class FakeGpioDriver : GpioDriver
{
    private readonly Dictionary<int, PinValue> _levels = [];
    private readonly Dictionary<int, PinMode> _modes = [];

    /// <summary>Whether its pins can take the pull-up; every other mode they always can.</summary>
    public bool SupportsPullUp { get; init; } = true;

    /// <summary>What an open throws, once noted, while it is set.</summary>
    public Exception? OpenFailure { get; set; }

    /// <summary>What a read throws, once counted, while it is set.</summary>
    public Exception? ReadFailure { get; set; }

    /// <summary>Each pin an open was asked for, in order, those that failed too.</summary>
    public List<int> OpenCalls { get; } = [];

    /// <summary>Each mode set, with its pin, in order.</summary>
    public List<(int Pin, PinMode Mode)> ModesSet { get; } = [];

    /// <summary>Each pin closed, in order.</summary>
    public List<int> Closed { get; } = [];

    /// <summary>How many reads were asked of it, those that failed too.</summary>
    public int Reads { get; private set; }

    /// <summary>How many times it was disposed.</summary>
    public int Disposals { get; private set; }

    /// <summary>Sets the level a pin reads.</summary>
    public void SetLevel(int pin, PinValue level) => _levels[pin] = level;

    /// <summary>As many pins as the Pi's header brings out.</summary>
    protected override int PinCount => 28;

    /// <summary>Notes the open, then fails it if a test asked.</summary>
    protected override void OpenPin(int pinNumber)
    {
        OpenCalls.Add(pinNumber);
        if (OpenFailure is not null) throw OpenFailure;
    }

    /// <summary>Notes the close.</summary>
    protected override void ClosePin(int pinNumber) => Closed.Add(pinNumber);

    /// <summary>Notes the mode, and keeps it for the pin.</summary>
    protected override void SetPinMode(int pinNumber, PinMode mode)
    {
        ModesSet.Add((pinNumber, mode));
        _modes[pinNumber] = mode;
    }

    /// <summary>The mode last set on the pin.</summary>
    protected override PinMode GetPinMode(int pinNumber) => _modes[pinNumber];

    /// <summary>Every mode but the pull-up, and the pull-up when the test allows it.</summary>
    protected override bool IsPinModeSupported(int pinNumber, PinMode mode) =>
        mode != PinMode.InputPullUp || SupportsPullUp;

    /// <summary>Counts the read, fails it if a test asked, else gives the pin's level, low if none was set.</summary>
    protected override PinValue Read(int pinNumber)
    {
        Reads++;
        if (ReadFailure is not null) throw ReadFailure;
        return _levels.GetValueOrDefault(pinNumber, PinValue.Low);
    }

    /// <summary>The lines only read, so a write is never asked.</summary>
    protected override void Write(int pinNumber, PinValue value) => throw new NotSupportedException();

    /// <summary>The lines are polled, so no wait for an edge is ever asked.</summary>
    protected override WaitForEventResult WaitForEvent(int pinNumber, PinEventTypes eventTypes,
        CancellationToken cancellationToken) => throw new NotSupportedException();

    /// <summary>The lines are polled, so no callback is ever added.</summary>
    protected override void AddCallbackForPinValueChangedEvent(int pinNumber, PinEventTypes eventTypes,
        PinChangeEventHandler callback) => throw new NotSupportedException();

    /// <summary>The lines are polled, so no callback is ever removed.</summary>
    protected override void RemoveCallbackForPinValueChangedEvent(int pinNumber, PinChangeEventHandler callback) =>
        throw new NotSupportedException();

    /// <summary>Counts a disposal, leaving out the finalizer's.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing) Disposals++;
        base.Dispose(disposing);
    }
}
