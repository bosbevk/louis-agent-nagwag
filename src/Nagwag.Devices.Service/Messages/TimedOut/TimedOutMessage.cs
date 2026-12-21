using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.TimedOut.Holes;

namespace Nagwag.Devices.Service.Messages.TimedOut;

/// <summary>
/// What the device says of a call to a driver that ran past the deadline the service gave it: the call walked away
/// from, a later call refused while it still runs, and how it ended.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum TimedOutMessage
{
    [Description("""
        The call to {Parts} missed its deadline of {Deadline}, so its caller was let go; the call is left to end on
        its own, and no call with a deadline reaches those parts until it does.
        """)]
    [Holes(typeof(CallTimedOutHoles))]
    CallTimedOut,

    [Description("""
        A call to {Parts} was refused without reaching their driver, since an earlier call to them is still running
        past its deadline.
        """)]
    [Holes(typeof(CallRefusedWhileOverdueHoles))]
    CallRefusedWhileOverdue,

    [Description("The overdue call to {Parts} has finished, too late to count, so calls reach them again.")]
    [Holes(typeof(OverdueCallFinishedHoles))]
    OverdueCallFinished,

    [Description("""
        The overdue call to {Parts} has ended in a failure, too late to count, so calls reach them again: {Error}
        """)]
    [Holes(typeof(OverdueCallFailedHoles))]
    OverdueCallFailed
}
