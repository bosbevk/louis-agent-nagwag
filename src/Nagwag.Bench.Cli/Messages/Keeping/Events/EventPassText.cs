using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Passing;

namespace Nagwag.Bench.Cli.Messages.Keeping.Events;

/// <summary>How often somebody passed in a kept event, as the AI the person talks to reads it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum EventPassText
{
    [Description("""
        Times somebody passed: {Count}, each ended by more than {Seconds} seconds with nobody found. {People} {Passes}.
        """)]
    [Holes(typeof(PassesHoles))]
    Passes,

    [Description("Never more than 1 at once, so whether it was the same person each time can't be told.")]
    MayBeTheSame,

    [Description("Up to {People} at once.")]
    [Holes(typeof(PeopleAtOnceHoles))]
    AtOnce,

    [Description("{Number}) {From} to {Until}, {Way}, first seen {First}, last {Last}")]
    [Holes(typeof(OnePassHoles))]
    One,

    [Description("to the left")] ToTheLeft,

    [Description("to the right")] ToTheRight,

    [Description("to the left and came back")]
    LeftAndBack,

    [Description("to the right and came back")]
    RightAndBack,

    [Description("neither left nor right")]
    Neither,

    [Description("which way not seen")] NotKnown
}
