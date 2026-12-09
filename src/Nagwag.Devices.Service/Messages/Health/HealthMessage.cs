using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Health.Holes;

namespace Nagwag.Devices.Service.Messages.Health;

/// <summary>
/// What the device logs about a part's health: the part marked down by a fault in a call, a fault named for a part
/// the call didn't hold, or a part whose driver answers a new condition or reason.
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
    FailedPartNotInCall,

    [Description("{Part}'s driver now answers {Condition}.")]
    [Holes(typeof(PartAnsweredHoles))]
    PartAnswered,

    [Description("{Part}'s driver now answers {Condition}, because {Reason}.")]
    [Holes(typeof(PartAnsweredBecauseHoles))]
    PartAnsweredBecause
}
