using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.NoticeLog.Holes;

namespace Nagwag.Packs.Watch.Messages.NoticeLog;

/// <summary>
/// What the log keeps of the Eye's two sensors: each notice as one line with its times in UTC. A sensor notices
/// something, never somebody, since it can't tell which.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum NoticeLogMessage
{
    [Description("The Eye noticed something at {AtUtc}, by {Sensors}.")]
    [Holes(typeof(MovementHoles))]
    Movement,

    [Description("The Eye noticed the movement of {MovementAtUtc} by {Sensors} too.")]
    [Holes(typeof(JoinedHoles))]
    Joined,

    [Description("No reading of {Sensors} since {SinceUtc}, so something may be missed.")]
    [Holes(typeof(CantHearHoles))]
    CantHear,

    [Description("The Eye answers again, since {AtUtc}.")]
    [Holes(typeof(AnswersAgainHoles))]
    AnswersAgain,

    [Description("There are readings of {Sensors} again, since {AtUtc}.")]
    [Holes(typeof(HeardAgainHoles))]
    HeardAgain,

    [Description("No reading of {Sensors} from {FromUtc} to {ToUtc}, so something may have been missed.")]
    [Holes(typeof(GapHoles))]
    Gap,

    [Description("The listening to the Eye ended by a fault. This chat notices nothing more, so open it again.")]
    Ended,

    [Description("the motion sensor")] MotionSensor,

    [Description("the radar")] Radar,

    [Description("the motion sensor and the radar")]
    BothSensors
}
