using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Placing;

namespace Nagwag.Bench.Cli.Messages.Awake;

/// <summary>What the person reads of somebody who has no number yet, and of who they turned out to be.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum PlacingText
{
    [Description("There's a {Word}, I can't tell yet if I've seen them before.")]
    [Holes(typeof(NotPlacedHoles))]
    NotPlaced,

    [Description("There's a {Word} {Where}, I can't tell yet if I've seen them before.")]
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

    [Description("I haven't seen them before.")]
    NotSeenBefore,

    [Description("the {Called}")]
    [Holes(typeof(CalledHoles))]
    The,

    [Description("the other {Called}")]
    [Holes(typeof(CalledHoles))]
    TheOther,

    [Description("another {Called}")]
    [Holes(typeof(CalledHoles))]
    Another,

    [Description("{Word} in the {Clothes}")]
    [Holes(typeof(WornHoles))]
    InThe,

    [Description("somebody")] Somebody,

    [Description("somebody else")] SomebodyElse,

    [Description("somebody from before")] SomebodyOfBefore,

    [Description("them")] Them,

    [Description("the other person")] TheOtherPerson
}
