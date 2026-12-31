using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Reads.Holes;

namespace Nagwag.Devices.Service.Messages.Reads;

/// <summary>
/// What the service logs when the read gate refuses a resource, or a read it let through fails.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum ReadMessage
{
    [Description("""
        {Uri} is served, but the read gate has no rule for it, so it was answered as not found.
        """)]
    [Holes(typeof(NoReadRuleHoles))]
    NoReadRule,

    [Description("{Uri} may not be read while the camera is in {State}, so it was answered as not found.")]
    [Holes(typeof(ReadStateRefusedHoles))]
    ReadStateRefused,

    [Description("{Uri} failed with its part's fault, {Reason}.")]
    [Holes(typeof(ReadPartFailedHoles))]
    ReadPartFailed,

    [Description("{Uri} failed with no part at fault: {Error}")]
    [Holes(typeof(ReadFailedHoles))]
    ReadFailed
}
