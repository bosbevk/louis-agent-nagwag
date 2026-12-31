using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Finding.Holes;

namespace Nagwag.Packs.Watch.Messages.Finding;

/// <summary>What the person reads of each helper's own finding in a photo, and what an AI reads of a doubt.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum FindingMessage
{
    [Description("{People}, {Percent}% sure")]
    [Holes(typeof(FoundSureHoles))]
    OneFound,

    [Description("{People}, the surest {Percent}% sure")]
    [Holes(typeof(FoundSureHoles))]
    SeveralFound,

    [Description("a person or an animal")] PersonOrAnimal,

    [Description("nobody, but an animal")] OnlyAnAnimal,

    [Description("no answer in time")] NotLooked,

    [Description("{People} · {What}")]
    [Holes(typeof(CountedWithHoles))]
    CountedWith,

    [Description("too dark to tell")] TooDark,

    [Description("too blurred to tell")] TooBlurred,

    [Description("can't tell")] CannotTell,

    [Description("no answer came")] NoAnswer,

    [Description("""
        Sure: {Sure}. There may be more, up to {Most}, and that is not sure. The person finder counted {Finder}. The
        looking model counted {Asked} when it was asked only that, and {Told} in its full description. Tell of anybody
        beyond the sure ones only as a maybe, with no number of their own.
        """)]
    [Holes(typeof(HowManyIsUnsureHoles))]
    HowManyIsUnsure,

    [Description("Not sure, maybe another person: {Who}.")]
    [Holes(typeof(MaybeWhoHoles))]
    MaybeWho
}
