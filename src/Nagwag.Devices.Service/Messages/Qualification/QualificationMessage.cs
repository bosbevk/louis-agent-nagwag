using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Qualification.Holes;
using Nagwag.Devices.Service.Messages.Qualification.Holes.LeftOut;

namespace Nagwag.Devices.Service.Messages.Qualification;

/// <summary>
/// What the device says of its drivers' qualification at the start: a deadline it can't keep, a driver it walked away
/// from, how that abandoned attempt ended, an attempt that broke, and lights it couldn't hold dark.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum QualificationMessage
{
    [Description("""
        The qualification's wait Qualification:Deadline is {Value}, and a wait must be from {Shortest} to {Longest},
        the waits the device's clock can make, so the device service did not start. A duration is written as hours,
        minutes and seconds, such as "00:00:10".
        """)]
    [Holes(typeof(DeadlineOutsideLimitsHoles))]
    DeadlineOutsideLimits,

    [Description("""
        The qualification of {Parts} missed its deadline of {Deadline}, so they are held unavailable as timed out until
        the program stops, and the start goes on without them.
        """)]
    [Holes(typeof(AttemptAbandonedHoles))]
    AttemptAbandoned,

    [Description("""
        The qualification of {Parts} missed its deadline of {Deadline}, so they are unavailable until a trial has come
        back, and the start goes on without them.
        """)]
    [Holes(typeof(AttemptAbandonedUntilATrialHoles))]
    AttemptAbandonedUntilATrial,

    [Description("""
        The qualification of {Parts} missed its deadline of {Deadline}, so they are unavailable until a health check
        finds them well, and the start goes on without them.
        """)]
    [Holes(typeof(AttemptAbandonedUntilSeenWellHoles))]
    AttemptAbandonedUntilSeenWell,

    [Description("""
        The qualification of {Parts} broke with no part at fault: {Error}. They are unavailable, and the start goes on
        without them.
        """)]
    [Holes(typeof(AttemptBrokeHoles))]
    AttemptBroke,

    [Description("The lights' inhibit failed as the start went on without them: {Error}")]
    [Holes(typeof(LightsNotHeldDarkHoles))]
    LightsNotHeldDark,

    [Description("The abandoned qualification of {Parts} has finished, too late to count.")]
    [Holes(typeof(AbandonedAttemptFinishedHoles))]
    AbandonedAttemptFinished,

    [Description("The abandoned qualification of {Parts} has ended in a failure, too late to count: {Error}")]
    [Holes(typeof(AbandonedAttemptFailedHoles))]
    AbandonedAttemptFailed
}
