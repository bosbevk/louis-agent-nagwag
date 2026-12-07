using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Reads.Holes;

namespace Nagwag.Devices.Service.Messages.Reads;

/// <summary>
/// What a reader hears when a resource isn't read, and what the service logs when the gate refuses one.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum ReadMessage
{
    [Description("Unknown resource URI: '{Uri}'")]
    [Holes(typeof(ResourceNotFoundHoles))]
    ResourceNotFound,

    [Description("""
        {Uri} is served, but the read gate has no rule for it, so it was answered as not found.
        """)]
    [Holes(typeof(NoReadRuleHoles))]
    NoReadRule
}
