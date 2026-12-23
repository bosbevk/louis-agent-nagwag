using System.Device.Pwm;

namespace Nagwag.Devices.Drivers.Motors.Hardware.Pwm;

/// <summary>
/// A motor's pulse made by one of the board's own pulse chips, which goes on by itself, even after the program that
/// started it has died.
/// </summary>
/// <remarks>
/// Adapter. The library's channel sets the pulse's length and starts it. The stop is ours, on the kernel's own switch,
/// because the library's is never read back and needs a channel made first, and making one changes a pulse that is
/// still running before anyone knows where the motor stands.
/// </remarks>
/// <seealso href="https://github.com/dotnet/iot/blob/b9c9bb5ac2d32fe5626c08c8b9ec493fbd3296e5/src/System.Device.Gpio/System/Device/Pwm/Channels/UnixPwmChannel.cs">the library's channel on Linux</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class PwmPulseOutput : IPulseOutput, IDisposable
{
    /// <summary>How often a motor is sent its pulse.</summary>
    private const int PulsesPerSecond = 50;

    /// <summary>The time from one pulse's start to the next's.</summary>
    private const double PeriodMicroseconds = 1_000_000.0 / PulsesPerSecond;

    /// <summary>
    /// How long letting go waits for the kernel. A healthy call may already wait a second for a channel's files.
    /// </summary>
    private static readonly TimeSpan LongestLettingGo = TimeSpan.FromSeconds(2);

    private readonly Func<int, double, PwmChannel> _makeChannel;
    private readonly IPwmEnable _enable;
    private readonly TimeSpan _longestLettingGo;
    private readonly Lock _gate = new();
    private PwmChannel? _channel;
    private volatile bool _disposed;

    /// <summary>
    /// The pulse on the channel this makes, given the pulses a second and the part of each one's time that is on.
    /// Letting it go waits this long at most.
    /// </summary>
    internal PwmPulseOutput(Func<int, double, PwmChannel> makeChannel, IPwmEnable enable, TimeSpan longestLettingGo)
    {
        _makeChannel = makeChannel;
        _enable = enable;
        _longestLettingGo = longestLettingGo;
    }

    /// <summary>
    /// The pulse on this channel of this one of the board's own pulse chips. A chip that isn't there fails the first
    /// call, not this one.
    /// </summary>
    public static PwmPulseOutput Create(int chip, int channel) =>
        new((frequency, duty) => PwmChannel.Create(chip, channel, frequency, duty),
            SysfsPwmEnable.Create(chip, channel), LongestLettingGo);

    /// <inheritdoc />
    public void SendPulse(PulseWidth width)
    {
        double duty = width.Microseconds / PeriodMicroseconds;

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_channel is null)
            {
                // Making the channel sets its pulse at once, so one a dead program left on is stopped first.
                StopAndReadBack();
                _channel = _makeChannel(PulsesPerSecond, duty);
            }
            else
            {
                _channel.DutyCycle = duty;
            }

            // Last, so a motor never sees the pulse from before its stop.
            _channel.Start();
        }
    }

    /// <inheritdoc />
    public void StopPulse()
    {
        // Even one let go may be stopped: a pulse outlives everything here, and off is always allowed.
        lock (_gate) StopAndReadBack();
    }

    /// <summary>
    /// Lets the pulse go, which stops the one it set, and comes back after a while even when the kernel doesn't answer.
    /// No pulse starts here again.
    /// </summary>
    public void Dispose()
    {
        _disposed = true;

        // Letting go is the kernel's work too, and a call that hangs there must not keep the program from ending.
        var lettingGo = Task.Run(LetGo);

        // Left alone, it still stops the pulse as soon as the kernel answers.
        if (Task.WaitAny([lettingGo], _longestLettingGo) < 0) return;

        // It has ended by now, so this waits for nothing, and a failure comes out as it was thrown.
        lettingGo.GetAwaiter().GetResult();
    }

    /// <summary>Lets the channel go, when there is one.</summary>
    private void LetGo()
    {
        // Under the same lock as a pulse being set, so none starts on a channel that is being let go.
        lock (_gate)
        {
            _channel?.Dispose();
            _channel = null;
        }
    }

    /// <summary>Turns the pulse off if it is on, and believes only what the switch then reads.</summary>
    private void StopAndReadBack()
    {
        if (!_enable.IsOn()) return;

        _enable.TurnOff();
        if (_enable.IsOn()) throw new IOException();
    }
}
