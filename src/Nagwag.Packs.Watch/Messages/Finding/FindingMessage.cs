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
    MaybeWho,

    [Description("""
        Who said what of people in this picture: RF-DETR, which only finds people and animals: {Finder}. The looking
        model, asked only that: {Model}.
        """)]
    [Holes(typeof(WhoSaidWhatHoles))]
    WhoSaidWhat,

    [Description("""
        Sure: {Sure}. There may be more, up to {Most}, and that is not sure. Say so with who said what, and tell of
        anybody beyond the sure ones only as a maybe.
        """)]
    [Holes(typeof(MoreUnsureHoles))]
    MoreUnsure,

    [Description("""
        So nobody is sure to be there, and nobody is sure to be gone. If one of the two saw somebody, say who did, and
        that somebody may be there. Give no number and describe nobody.
        """)]
    NobodySure,

    [Description("""
        This answer comes from the looking model alone, which can take a thing for a person. If it speaks of somebody
        whom the check of this picture didn't make sure, tell of them only as a maybe.
        """)]
    AnswerUnchecked
}
