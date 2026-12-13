using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Reads.Holes;

namespace Nagwag.Devices.Service.Messages.Reads;

/// <summary>
/// What a caller reads when a resource isn't found, in the MCP SDK's own words for an unknown resource, kept exact so a
/// caller hears the same either way, and when a read failed on the device, one fixed message.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum ReadToolMessage
{
    [Description("Unknown resource URI: '{Uri}'")]
    [Holes(typeof(ResourceNotFoundHoles))]
    ResourceNotFound,

    [Description("The device failed this read. Diagnostic details are recorded in the device log.")]
    ReadFailed
}
