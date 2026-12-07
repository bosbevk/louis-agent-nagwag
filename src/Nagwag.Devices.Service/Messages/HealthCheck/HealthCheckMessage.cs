using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.HealthCheck.Holes;

namespace Nagwag.Devices.Service.Messages.HealthCheck;

/// <summary>
/// What the device logs about asking a driver how its parts are doing: a check that fails, answers for the wrong
/// parts, answers again, answers only with one part's fault, reports a fault for a part not its own, or says a part
/// isn't fitted or isn't monitored.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum HealthCheckMessage
{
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
    HealthCheckAnsweredWrong,

    [Description("""
        The health check answered only that {Part} failed, so {Siblings} keep their last health, unseen, until it
        answers for them again.
        """)]
    [Holes(typeof(HealthCheckAnsweredOnlyFaultHoles))]
    HealthCheckAnsweredOnlyFault,

    [Description("""
        The health check for {Parts} reported {Part} as failed, but it isn't one of its parts. No part was marked
        down, and the driver's parts remain unseen.
        """)]
    [Holes(typeof(HealthCheckNamedAnotherPartHoles))]
    HealthCheckNamedAnotherPart,

    [Description("""
        The health check of {Parts} answered that {Part} is {Condition}, {Reason}, but the device's setup says that,
        not its driver, so its answer was set aside and their last health stands, unseen.
        """)]
    [Holes(typeof(HealthCheckAnsweredSetupHoles))]
    HealthCheckAnsweredSetup
}
