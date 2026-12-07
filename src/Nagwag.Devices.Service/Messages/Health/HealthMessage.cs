using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Health.Holes;

namespace Nagwag.Devices.Service.Messages.Health;

/// <summary>
/// What the device logs about a fault a driver reports in one of its parts during a call: the part marked down, or a
/// fault named for a part the call didn't hold.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum HealthMessage
{
    [Description("{Part} was marked down as {Reason}.")]
    [Holes(typeof(PartMarkedDownHoles))]
    PartMarkedDown,

    [Description("{Part} was marked down as {Reason}. Its driver said: {Detail}")]
    [Holes(typeof(PartMarkedDownSayingHoles))]
    PartMarkedDownSaying,

    [Description("""
        A driver reported {Part} failed during a call for {CallParts}, which doesn't hold it, so no part was marked
        down.
        """)]
    [Holes(typeof(FailedPartNotInCallHoles))]
    FailedPartNotInCall
}
