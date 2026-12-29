using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Open.Holes;

namespace Nagwag.Packs.Watch.Messages.Open;

/// <summary>
/// How the program tells of what stays open in a visit: a thing on the list, or that the person was told to get up.
/// Nothing here ever says that it is over, since no photo can show that.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum OpenMessage
{
    [Description("Still open: the {Thing}, last seen {Seen}.")]
    [Holes(typeof(ThingSeenHoles))]
    ThingIsOpen,

    [Description("It isn't in the newest picture, which doesn't mean it is gone.")]
    NotInTheNewest,

    [Description("Still open: you told the person to get up at {Time}.")]
    [Holes(typeof(TimeHoles))]
    YouToldToGetUp,

    [Description("Still open: the person was told to get up at {Time}.")]
    [Holes(typeof(TimeHoles))]
    ToldToGetUp,

    [Description("Never tell the person that they needn't get up, that nothing needs them or that it is over.")]
    NeverCalm,

    [Description("I see a {Thing}")]
    [Holes(typeof(ThingHoles))]
    SeesA,

    [Description("I see an {Thing}")]
    [Holes(typeof(ThingHoles))]
    SeesAn,

    [Description("I see the {Thing} again")]
    [Holes(typeof(ThingHoles))]
    SeesAgain,

    [Description("{Who} has it")]
    [Holes(typeof(WhoHoles))]
    HasIt,

    [Description("with {Who}")]
    [Holes(typeof(WhoHoles))]
    With,

    [Description("The {Thing} is out of sight. It was {Seen}")]
    [Holes(typeof(ThingSeenHoles))]
    OutOfSight,

    [Description("a moment ago")] AMomentAgo,

    [Description("at {Time}")]
    [Holes(typeof(TimeHoles))]
    AtTime,

    [Description("there")] There,

    [Description("The {Thing} was last seen {Seen}.")]
    [Holes(typeof(ThingSeenHoles))]
    LastSeen
}
