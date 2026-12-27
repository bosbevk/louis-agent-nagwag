using Nagwag.Devices.Drivers.Camera.Heat.Hardware;

namespace Nagwag.Devices.Drivers.Camera.Heat.Power;

/// <summary>
/// Whether the camera can be closed, by the ends of its programs and the looks at its power: it can't once a program
/// wouldn't end, or once it is still on 10 seconds after its last one. Only a look that sees it off ends that.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class ClosingWatch
{
    // Since when the camera may be on with no program there: the end of its last one, or the first look that found it
    // on after one that found it off. None while it is off, or this start never used it and nobody saw it on.
    private TimeSpan? _mayBeOnSince;

    // A program of it was held that couldn't be ended.
    private bool _wasHeld;

    /// <summary>Whether it is still on though no program is there, for longer than a healthy one ever is.</summary>
    public bool IsLeftOn { get; private set; }

    /// <summary>Whether it can't be closed, for either reason.</summary>
    public bool WontClose => _wasHeld || IsLeftOn;

    /// <summary>Hears that a program of the camera has ended, after which it stays on for some seconds.</summary>
    public void HearTheEnd(TimeSpan at) => _mayBeOnSince = at;

    /// <summary>Hears that a program of it is held that couldn't be ended.</summary>
    public void HearOfAHeldProgram() => _wasHeld = true;

    /// <summary>
    /// Takes one look at a camera with no program of its own there. One that couldn't be read says neither on nor off,
    /// so it changes nothing, and a camera that somebody else has on is not left on.
    /// </summary>
    public void TakeLook(TimeSpan at, CameraPowerStatus power, bool isSomebodyElses)
    {
        if (isSomebodyElses)
        {
            // It may stay on for some seconds after that program too, so the count begins at the first look after it.
            _mayBeOnSince = null;
            return;
        }

        if (power is CameraPowerStatus.NotKnown) return;

        if (power is CameraPowerStatus.Off)
        {
            (_mayBeOnSince, _wasHeld, IsLeftOn) = (null, false, false);
            return;
        }

        _mayBeOnSince ??= at;
        IsLeftOn |= at - _mayBeOnSince >= HeatLimits.LongestLeftOn;
    }
}
