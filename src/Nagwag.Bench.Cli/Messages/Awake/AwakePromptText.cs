using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Sensing;

namespace Nagwag.Bench.Cli.Messages.Awake;

/// <summary>What the AI that is woken reads each time, a line for each thing it should know.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum AwakePromptText
{
    [Description("The program wakes you: the sensors noticed something. It is a new visit.")]
    NewVisit,

    [Description("The program wakes you: the sensors noticed more in the visit you were woken for before.")]
    SameVisit,

    [Description("- {At}: the {Sensors}")]
    [Holes(typeof(MovedHoles))]
    Moved,

    [Description("motion sensor")] MotionSensor,

    [Description("radar")] Radar,

    [Description("motion sensor and the radar")]
    BothSensors,

    [Description("The {Sensors} can't be heard now, so it may have missed something.")]
    [Holes(typeof(SensorsHoles))]
    Lost,

    [Description("You can't look: the person hasn't allowed pictures to go to you. Tell them that something moved " +
                 "and that you can't look, and end your turn with CannotTell.")]
    CantLook,

    [Description("""

        Your own notes, which the program keeps for you. They are what you did before, and the person wrote none:
        """)]
    Notes,

    [Description("- You told the person nothing yet in this chat.")]
    NothingToldYet,

    [Description("- {At}: you told the person \"{Said}\"")]
    [Holes(typeof(ToldHoles))]
    ToldBefore,

    [Description("- Your last turn came to nothing. The person knows that already, so it is no news.")]
    LastFailed
}
