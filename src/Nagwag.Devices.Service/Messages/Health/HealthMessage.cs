using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Health.Holes;

namespace Nagwag.Devices.Service.Messages.Health;

/// <summary>
/// What the device logs about a driver's fault in one of its parts, and about a driver whose health check fails,
/// answers for the wrong parts, or answers again.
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

    [Description("The health check of {Parts} failed, so their last health stands, unseen: {Error}")]
    [Holes(typeof(HealthCheckFailedHoles))]
    HealthCheckFailed,

    [Description("The health check of {Parts} answers again.")]
    [Holes(typeof(HealthCheckAnswersHoles))]
    HealthCheckAnswers,

    [Description("""
        The health check of {Parts} answered for [{Answered}], not once for each of them, so its answer was set aside
        and their last health stands, unseen.
        """)]
    [Holes(typeof(HealthCheckAnsweredWrongHoles))]
    HealthCheckAnsweredWrong
}
