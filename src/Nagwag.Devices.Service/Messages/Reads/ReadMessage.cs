using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Reads.Holes;

namespace Nagwag.Devices.Service.Messages.Reads;

/// <summary>
/// What the service logs when the read gate meets a resource it has no rule for, or a read it let through fails.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum ReadMessage
{
    [Description("""
        {Uri} is served, but the read gate has no rule for it, so it was answered as not found.
        """)]
    [Holes(typeof(NoReadRuleHoles))]
    NoReadRule,

    [Description("{Uri} failed with its part's fault, {Reason}.")]
    [Holes(typeof(ReadPartFailedHoles))]
    ReadPartFailed,

    [Description("{Uri} failed with no part at fault: {Error}")]
    [Holes(typeof(ReadFailedHoles))]
    ReadFailed
}
