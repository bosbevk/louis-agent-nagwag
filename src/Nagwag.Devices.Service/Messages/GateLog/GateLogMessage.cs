using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.GateLog.Holes;

namespace Nagwag.Devices.Service.Messages.GateLog;

/// <summary>
/// What the camera's gate logs about a call it let in that didn't end as its tool answered, or one it failed to decide
/// on, and the words of a tool reached with no ticket from it, which the gate logs as the device's own failure.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum GateLogMessage
{
    [Description("{Tool}'s arguments couldn't be read, and its caller was told to check them: {Error}")]
    [Holes(typeof(ArgumentsNotReadHoles))]
    ArgumentsNotRead,

    [Description("{Tool} was cut off as the camera left {State}, and its caller was told to ask again.")]
    [Holes(typeof(CallCutOffHoles))]
    CallCutOff,

    [Description("{Tool} failed with its part's fault, {Reason}.")]
    [Holes(typeof(ToolPartFailedHoles))]
    ToolPartFailed,

    [Description("{Tool} failed with no part at fault: {Error}")]
    [Holes(typeof(ToolFailedHoles))]
    ToolFailed,

    [Description("Deciding whether {Tool} may run failed, so the call was answered as failed: {Error}")]
    [Holes(typeof(AdmissionFailedHoles))]
    AdmissionFailed,

    [Description("A call of {Tool} reached the tool with no ticket from the gate, so nothing was asked.")]
    [Holes(typeof(NoTicketHoles))]
    NoTicket
}
