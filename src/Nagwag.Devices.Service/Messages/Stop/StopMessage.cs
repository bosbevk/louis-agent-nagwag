using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Stop.Holes;

namespace Nagwag.Devices.Service.Messages.Stop;

/// <summary>
/// What the device says of its own orderly stop: a deadline it can't keep, an inhibit that failed or never answered, a
/// stop of the lights or of another driver that failed, abandoned attempts that never completed in time, and the
/// stop's failure the program hears.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum StopMessage
{
    [Description("""
        The stop's wait OrderlyStop:Deadline is {Value}, and a wait must be from {Shortest} to {Longest}, the waits
        the device's clock can make, so the device service did not start. A duration is written as hours, minutes and
        seconds, such as "00:00:10".
        """)]
    [Holes(typeof(StopDeadlineOutsideLimitsHoles))]
    StopDeadlineOutsideLimits,

    [Description("The lights' inhibit failed at the stop: {Error}")]
    [Holes(typeof(InhibitFailedHoles))]
    InhibitFailed,

    [Description("the lights didn't answer within {Longest}, so nobody can say that they are dark")]
    [Holes(typeof(InhibitNeverAnsweredHoles))]
    InhibitNeverAnswered,

    [Description("The lights' stop didn't finish, so their marker stays as it was found: {Error}")]
    [Holes(typeof(LightsStopFailedHoles))]
    LightsStopFailed,

    [Description("The stop of the driver for {Parts} didn't finish, so its own work may still be running: {Error}")]
    [Holes(typeof(DriverStopFailedHoles))]
    DriverStopFailed,

    [Description("An abandoned qualification never completed before the stop's deadline; the program ends anyway.")]
    AbandonedNeverCompleted,

    [Description("""
        The device's orderly stop didn't finish cleanly, so its lights may not be held dark or their clean off saved;
        what failed is beneath this.
        """)]
    StopFailed
}
