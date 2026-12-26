using System.Device.Pwm;
using System.Globalization;

namespace Nagwag.Devices.Drivers.Tests.Motors.Hardware.Pwm;

/// <summary>
/// The library's pulse channel, with no chip beneath it. It turns the same switch on and off that the kernel would, and
/// notes every call in the log it shares with that switch.
/// </summary>
internal sealed class FakePwmChannel : PwmChannel
{
    private readonly List<string> _log;
    private readonly FakePwmEnable _enable;
    private int _frequency;
    private double _dutyCycle;

    /// <summary>A channel made at this many pulses a second and this part of each one on.</summary>
    public FakePwmChannel(List<string> log, FakePwmEnable enable, int frequency, double dutyCycle)
    {
        _log = log;
        _enable = enable;
        _frequency = frequency;
        _dutyCycle = dutyCycle;
        _log.Add(string.Create(CultureInfo.InvariantCulture, $"made at {frequency} a second, {dutyCycle:0.####} on"));
    }

    /// <summary>What happens as the channel is let go, before it is: a hang or a failure of the kernel's.</summary>
    public Action WhileLettingGo { get; init; } = () => { };

    /// <summary>How many pulses a second.</summary>
    public override int Frequency
    {
        get => _frequency;
        set
        {
            _frequency = value;
            _log.Add(string.Create(CultureInfo.InvariantCulture, $"set to {value} a second"));
        }
    }

    /// <summary>The part of each pulse's turn that is on.</summary>
    public override double DutyCycle
    {
        get => _dutyCycle;
        set
        {
            _dutyCycle = value;
            _log.Add(string.Create(CultureInfo.InvariantCulture, $"set to {value:0.####} on"));
        }
    }

    /// <summary>Starts the pulse.</summary>
    public override void Start()
    {
        _log.Add("started");
        _enable.On = true;
    }

    /// <summary>The library's own stop, which nobody reads back.</summary>
    public override void Stop()
    {
        _log.Add("stopped by the library");
        _enable.On = false;
    }

    /// <summary>Lets the channel go, which also stops it.</summary>
    protected override void Dispose(bool disposing)
    {
        WhileLettingGo();
        _log.Add("let go");
        _enable.On = false;
    }
}
