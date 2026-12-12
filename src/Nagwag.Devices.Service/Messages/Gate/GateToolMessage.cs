using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Messages.Gate.Holes.Arguments;

namespace Nagwag.Devices.Service.Messages.Gate;

/// <summary>
/// What a caller hears when the camera's gate doesn't let its call in, and why, arguments it refused among them, or
/// when a call it let in had arguments that couldn't be read, was cut off by a change of state, or failed on the
/// device.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum GateToolMessage
{
    [Description("{Tool} wasn't let in by the camera's gate, so nothing was asked.")]
    [Holes(typeof(NotAdmittedHoles))]
    NotAdmitted,

    [Description("{Tool} isn't allowed while the camera is in {State}, so nothing was asked.")]
    [Holes(typeof(StateRefusedHoles))]
    StateRefused,

    [Description("{Tool} isn't a tool of this device, so nothing was asked.")]
    [Holes(typeof(NotAToolHoles))]
    NotATool,

    [Description("{Tool} needs a part that isn't ok, so nothing was asked: {Parts}.")]
    [Holes(typeof(PartsNotOkHoles))]
    PartsNotOk,

    [Description("{Part} is {Condition}, {Reason}")]
    [Holes(typeof(PartNotOkHoles))]
    PartNotOk,

    [Description("The arguments for {Tool} couldn't be read against its input schema; check each one and call again.")]
    [Holes(typeof(ArgumentsUnreadableHoles))]
    ArgumentsUnreadable,

    [Description("""
        The arguments for {Tool} don't match its input schema exactly, so nothing was asked; give each value just as
        the schema lists it, and call again.
        """)]
    [Holes(typeof(ArgumentRefusedHoles))]
    ArgumentRefused,

    [Description("The camera's state changed while this call ran; ask again.")]
    StateChangedDuringCall,

    [Description("The device failed this call. Diagnostic details are recorded in the device log.")]
    ToolFailed
}
