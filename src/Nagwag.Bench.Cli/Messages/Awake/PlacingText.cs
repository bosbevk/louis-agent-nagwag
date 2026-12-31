using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Placing;

namespace Nagwag.Bench.Cli.Messages.Awake;

/// <summary>What the person reads of somebody who has no number yet, and of who they turned out to be.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum PlacingText
{
    [Description("There's a {Word}, I can't tell yet if {Doubt}.")]
    [Holes(typeof(NotPlacedHoles))]
    NotPlaced,

    [Description("There's a {Word} {Where}, I can't tell yet if {Doubt}.")]
    [Holes(typeof(NotPlacedThereHoles))]
    NotPlacedThere,

    [Description("Somebody or an animal is there, I can't tell which.")]
    MayBeAnimal,

    [Description("Somebody or an animal is there {Where}, I can't tell which.")]
    [Holes(typeof(ThereHoles))]
    MayBeAnimalThere,

    [Description("a {Word} I can't place yet")]
    [Holes(typeof(UnplacedHoles))]
    Unplaced,

    [Description("it's {Names}")]
    [Holes(typeof(TheirNamesHoles))]
    ItIsThem,

    [Description("I've seen them before")] SeenBefore,

    [Description("It isn't {Names}.")]
    [Holes(typeof(TheirNamesHoles))]
    ItIsNotThem,

    [Description("I haven't seen them before.")]
    NotSeenBefore,

    [Description("{Before} He's {Name} now.")]
    [Holes(typeof(NowKnownHoles))]
    HeIsNew,

    [Description("{Before} She's {Name} now.")]
    [Holes(typeof(NowKnownHoles))]
    SheIsNew,

    [Description("somebody")] Somebody,

    [Description("somebody else")] SomebodyElse,

    [Description("somebody from before")] SomebodyOfBefore
}
