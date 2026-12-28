using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Tools;

/// <summary>
/// Why a device didn't do what a tool was called for, where a program may act on it without reading the words, each
/// with the name it travels by.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum ToolRefusal
{
    /// <summary>
    /// The state the device is in doesn't allow the call, so nothing was asked of any part, and it can only work once
    /// the device is in another state.
    /// </summary>
    [WireName("state_refused")] StateRefused,

    /// <summary>
    /// The device's state changed after it let the call in, and that alone ended the call, so the same call may work
    /// now. Speech that was cut off never carries it, since some of it was heard already.
    /// </summary>
    [WireName("state_changed")] StateChanged,

    /// <summary>
    /// The camera takes fewer photos for now and this one came before its time. The seconds left travel beside it.
    /// </summary>
    [WireName("too_soon")] TooSoon,

    /// <summary>
    /// The camera is at work on something else. Nobody can tell when that ends, so no seconds travel beside it.
    /// </summary>
    [WireName("camera_busy")] CameraBusy
}
