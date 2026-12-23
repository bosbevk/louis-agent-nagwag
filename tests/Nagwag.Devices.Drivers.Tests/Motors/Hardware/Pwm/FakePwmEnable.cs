using Nagwag.Devices.Drivers.Motors.Hardware.Pwm;

namespace Nagwag.Devices.Drivers.Tests.Motors.Hardware.Pwm;

/// <summary>
/// The kernel's switch for one pulse, with no kernel beneath it. It can be on from the start, as a dead program leaves
/// it, stuck on, or unreadable, and notes every call in the log it is given.
/// </summary>
internal sealed class FakePwmEnable(List<string> log) : IPwmEnable
{
    /// <summary>Whether the pulse is on now.</summary>
    public bool On { get; set; }

    /// <summary>Whether turning it off is noted and then changes nothing.</summary>
    public bool StuckOn { get; set; }

    /// <summary>What a read throws, once noted, while it is set.</summary>
    public Exception? ReadFailure { get; set; }

    /// <inheritdoc />
    public bool IsOn()
    {
        if (ReadFailure is not null)
        {
            log.Add("read nothing");
            throw ReadFailure;
        }

        log.Add(On ? "read on" : "read off");
        return On;
    }

    /// <inheritdoc />
    public void TurnOff()
    {
        log.Add("turned off");
        On = StuckOn;
    }
}
