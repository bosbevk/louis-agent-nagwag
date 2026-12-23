using System.Device.Gpio;
using System.Diagnostics;

namespace Nagwag.Devices.Drivers.Tests.Gpio;

/// <summary>
/// A GPIO driver with no board beneath it, for the library's real controller to sit on. It notes all it is told, holds
/// each pin's level, stamps each write with the machine's own fine clock, and fails or holds a call when a test asks.
/// </summary>
/// <seealso href="https://github.com/dotnet/iot/blob/b9c9bb5ac2d32fe5626c08c8b9ec493fbd3296e5/src/System.Device.Gpio/System/Device/Gpio/Drivers/RaspberryPi3LinuxDriver.cs">the library's driver on the Pi, whose order of calls it copies</seealso>
internal sealed class FakeGpioDriver : GpioDriver
{
    private readonly Lock _gate = new();
    private readonly Dictionary<int, PinValue> _levels = [];
    private readonly Dictionary<int, PinMode> _modes = [];
    private readonly List<string> _told = [];
    private readonly List<LevelWrite> _writes = [];

    private readonly TaskCompletionSource _readIsHeld = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _readMayGoOn = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int? _heldPin;
    private PinValue? _failingLevel;

    /// <summary>Whether its pins can take the pull-up; every other mode they always can.</summary>
    public bool SupportsPullUp { get; init; } = true;

    /// <summary>What an open throws, once noted, while it is set.</summary>
    public Exception? OpenFailure { get; set; }

    /// <summary>What a read throws, once counted, while it is set.</summary>
    public Exception? ReadFailure { get; set; }

    /// <summary>What runs inside each write that makes a pin rise, as a wire on it would feel it.</summary>
    public Action? WhenAPinRises { get; init; }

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

    /// <summary>Done once the read that is to be held is in.</summary>
    public Task ReadIsHeld => _readIsHeld.Task;

    /// <summary>Every mode and every level it was told, in order, a write that failed too.</summary>
    public IReadOnlyList<string> Told
    {
        get
        {
            lock (_gate) return [.. _told];
        }
    }

    /// <summary>Every write that was made, in order.</summary>
    public IReadOnlyList<LevelWrite> Writes
    {
        get
        {
            lock (_gate) return [.. _writes];
        }
    }

    /// <summary>How often a pin went from low to high.</summary>
    public int Rises => Writes.Count(write => write.IsChange && write.Level == PinValue.High);

    /// <summary>Sets the level a pin reads.</summary>
    public void SetLevel(int pin, PinValue level) => _levels[pin] = level;

    /// <summary>Holds every read of this pin, once it is in, until the test lets it go on.</summary>
    public void HoldReadsOf(int pin) => _heldPin = pin;

    /// <summary>Lets a held read go on, and holds none after it.</summary>
    public void LetReadsGoOn() => _readMayGoOn.TrySetResult();

    /// <summary>Makes the next write of this level fail and leave the pin as it was. The one after it works.</summary>
    public void FailTheNext(PinValue level) => _failingLevel = level;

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
        lock (_gate)
        {
            _told.Add($"{pinNumber} is {mode}");
            ModesSet.Add((pinNumber, mode));
            _modes[pinNumber] = mode;
        }
    }

    /// <summary>The level first and the mode after it, as the library's own driver does it on the Pi.</summary>
    protected override void SetPinMode(int pinNumber, PinMode mode, PinValue initialValue)
    {
        Write(pinNumber, initialValue);
        SetPinMode(pinNumber, mode);
    }

    /// <summary>The mode last set on the pin.</summary>
    protected override PinMode GetPinMode(int pinNumber)
    {
        lock (_gate) return _modes[pinNumber];
    }

    /// <summary>Every mode but the pull-up, and the pull-up when the test allows it.</summary>
    protected override bool IsPinModeSupported(int pinNumber, PinMode mode) =>
        mode != PinMode.InputPullUp || SupportsPullUp;

    /// <summary>
    /// Counts the read, fails or holds it if a test asked, else gives the pin's level, low if none was set.
    /// </summary>
    protected override PinValue Read(int pinNumber)
    {
        Reads++;
        if (ReadFailure is not null) throw ReadFailure;
        if (_heldPin == pinNumber) HoldThisRead();
        lock (_gate) return _levels.GetValueOrDefault(pinNumber, PinValue.Low);
    }

    /// <summary>Notes the level, and stamps the write as it begins and as it is done, unless it was to fail.</summary>
    protected override void Write(int pinNumber, PinValue value)
    {
        long beganAt = Stopwatch.GetTimestamp();
        bool isChange = Keep(pinNumber, value);
        if (isChange && value == PinValue.High) WhenAPinRises?.Invoke();
        lock (_gate) _writes.Add(new LevelWrite(value, isChange, beganAt, Stopwatch.GetTimestamp()));
    }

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

    /// <summary>Holds this very thread until the test lets it go, as a read stuck in the kernel would.</summary>
    private void HoldThisRead()
    {
        _readIsHeld.TrySetResult();
        _readMayGoOn.Task.Wait();
    }

    /// <summary>Keeps the pin's new level, and says whether that changed it. A pin's first level does.</summary>
    private bool Keep(int pin, PinValue level)
    {
        lock (_gate)
        {
            _told.Add($"{pin} {level}");
            if (_failingLevel == level)
            {
                _failingLevel = null;
                throw new IOException();
            }

            bool isChange = !_levels.TryGetValue(pin, out var before) || before != level;
            _levels[pin] = level;
            return isChange;
        }
    }

    /// <summary>One write of a level, whether it changed the pin, and when it began and was done.</summary>
    public readonly record struct LevelWrite(PinValue Level, bool IsChange, long BeganAt, long DoneAt)
    {
        /// <summary>How long after this write was done the pin was left alone, up to this moment.</summary>
        public TimeSpan LeftAloneUntil(long moment) => Stopwatch.GetElapsedTime(DoneAt, moment);
    }
}
