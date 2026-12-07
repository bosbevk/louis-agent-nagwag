using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Gate.Holes;

namespace Nagwag.Devices.Service.Messages.Gate;

/// <summary>What a caller hears when the camera's gate doesn't let its call in, and why.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum GateMessage
{
    [Description("""
        {Tool} wasn't let in by the camera's gate, so nothing was asked.
        """)]
    [Holes(typeof(NotAdmittedHoles))]
    NotAdmitted,

    [Description("""
        {Tool} isn't allowed while the camera is in {State}, so nothing was asked.
        """)]
    [Holes(typeof(StateRefusedHoles))]
    StateRefused,

    [Description("""
        {Tool} isn't a tool of this device, so nothing was asked.
        """)]
    [Holes(typeof(NotAToolHoles))]
    NotATool,

    [Description("""
        {Tool} needs a part that isn't ok, so nothing was asked: {Parts}.
        """)]
    [Holes(typeof(PartsNotOkHoles))]
    PartsNotOk,

    [Description("""
        {Part} is {Condition}, {Reason}
        """)]
    [Holes(typeof(PartNotOkHoles))]
    PartNotOk
}
