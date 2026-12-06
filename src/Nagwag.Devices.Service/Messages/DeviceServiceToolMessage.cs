using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Holes;

namespace Nagwag.Devices.Service.Messages;

/// <summary>What the device service's tools answer a caller in words, read by the model that called them.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum DeviceServiceToolMessage
{
    [Description("The camera can't turn to {Degrees} degrees, only {MinDegrees} to {MaxDegrees}. It did not move.")]
    [Holes(typeof(PanPastLimitHoles))]
    PanPastLimit,

    [Description("The camera is still turning to {Degrees} degrees. Ask again once it has stopped.")]
    [Holes(typeof(CameraTurningHoles))]
    CameraTurning
}
