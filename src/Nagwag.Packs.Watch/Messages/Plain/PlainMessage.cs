using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Room.Holes;

namespace Nagwag.Packs.Watch.Messages.Plain;

/// <summary>
/// The story of a visit as the person reads it in the chat: whole sentences about somebody, with a number only when
/// nothing else tells two people apart.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
internal enum PlainMessage
{
    [Description("somebody")]
    Somebody,

    [Description("somebody else")]
    SomebodyElse,

    [Description("somebody in {Words}")]
    [Holes(typeof(WordsHoles))]
    SomebodyIn,

    [Description("somebody else, in {Words},")]
    [Holes(typeof(WordsHoles))]
    SomebodyElseIn,

    [Description("they")]
    They,

    [Description("they are")]
    TheyAre,

    [Description("they have")]
    TheyHave,

    [Description("both of them are")]
    BothAre,

    [Description("they are all")]
    AllAre,

    [Description("{Words} is")]
    [Holes(typeof(WordsHoles))]
    OneIs,

    [Description("{Words} has")]
    [Holes(typeof(WordsHoles))]
    OneHas,

    [Description("they seem")]
    TheySeem,

    [Description("{Words} seems")]
    [Holes(typeof(WordsHoles))]
    OneSeems,

    [Description("{Words} what looks like a weapon or a break-in tool")]
    [Holes(typeof(WordsHoles))]
    LooksArmed,

    [Description("{Words} to be trying a gate, a door or a car")]
    [Holes(typeof(WordsHoles))]
    TriesAWayIn,

    [Description("{Words} to be climbing a wall or a fence")]
    [Holes(typeof(WordsHoles))]
    ClimbsAWall,

    [Description("{Words} seems to be covered")]
    [Holes(typeof(WordsHoles))]
    FaceIsCovered,

    [Description("their face")]
    TheirFace,

    [Description("the face of {Words}")]
    [Holes(typeof(WordsHoles))]
    FaceOf,

    [Description("{Before} been here for more than {Words}")]
    [Holes(typeof(WithHoles))]
    StaysLong,

    [Description("{Before}: {Words}")]
    [Holes(typeof(WithHoles))]
    Detail,

    [Description("{Words} people are")]
    [Holes(typeof(WordsHoles))]
    SeveralAre,

    [Description("{Words} more people are")]
    [Holes(typeof(WordsHoles))]
    MoreAre,

    [Description("I last saw {Before} at {Words}.")]
    [Holes(typeof(WithHoles))]
    LastSaw,

    [Description("{Before} was there at {Words}.")]
    [Holes(typeof(WithHoles))]
    WasThere,

    [Description("{Before} were there at {Words}.")]
    [Holes(typeof(WithHoles))]
    WereThere,

    [Description("{Words} people")]
    [Holes(typeof(WordsHoles))]
    People,

    [Description("the {Before} {Words}")]
    [Holes(typeof(WithHoles))]
    TheDressed,

    [Description("the one {Words}")]
    [Holes(typeof(WordsHoles))]
    TheOne,

    [Description("in the {Words}")]
    [Holes(typeof(WordsHoles))]
    InThe,

    [Description("person {Words}")]
    [Holes(typeof(WordsHoles))]
    Numbered,

    [Description("the one I couldn't place")]
    TheUnplaced,

    [Description("{Before} {Words}.")]
    [Holes(typeof(WithHoles))]
    Now,

    [Description("I think {Before} {Words}.")]
    [Holes(typeof(WithHoles))]
    NowIThink,

    [Description("{Before} back{Words}.")]
    [Holes(typeof(WithHoles))]
    Back,

    [Description("I think {Before} back{Words}.")]
    [Holes(typeof(WithHoles))]
    BackIThink,

    [Description("{Before} still there{Words}.")]
    [Holes(typeof(WithHoles))]
    StillThere,

    [Description("They are still there.")]
    CrowdStillThere,

    [Description("{Words} gone. I didn't see which way they went.")]
    [Holes(typeof(WordsHoles))]
    Gone,

    [Description("{Words} gone.")]
    [Holes(typeof(WordsHoles))]
    IsGone,

    [Description("{Words} left.")]
    [Holes(typeof(WordsHoles))]
    Left,

    [Description("{Before} wearing {Words}. It may be somebody else.")]
    [Holes(typeof(WithHoles))]
    Wearing,

    [Description("I can't see enough to tell if it is still {Words}.")]
    [Holes(typeof(WordsHoles))]
    CannotTellIfStill,

    [Description("them")]
    Them,

    [Description("I can't tell yet if I've seen them before.")]
    NotPlaced,

    [Description("They look like the one from before.")]
    LikeBefore,

    [Description("The one I couldn't place looks like {Words}.")]
    [Holes(typeof(WordsHoles))]
    LikeOne,

    [Description("I haven't seen them before.")]
    New,

    [Description("I see {Sure}, maybe {Most}.")]
    [Holes(typeof(MaybeMoreHoles))]
    MaybeMore,

    [Description("there")]
    There,

    [Description("one is {Words}")]
    [Holes(typeof(WordsHoles))]
    One,

    [Description("{Before}, and {Words}")]
    [Holes(typeof(WithHoles))]
    AndLast,

    [Description("{Before} and {Words}")]
    [Holes(typeof(WithHoles))]
    And,

    [Description("{Before} with {Words}")]
    [Holes(typeof(WithHoles))]
    With,

    [Description("a {Words}")]
    [Holes(typeof(WordsHoles))]
    A,

    [Description("an {Words}")]
    [Holes(typeof(WordsHoles))]
    An,

    [Description("another {Words}")]
    [Holes(typeof(WordsHoles))]
    Another,

    [Description("parked {Words}")]
    [Holes(typeof(WordsHoles))]
    Parked,

    [Description("{Words} now")]
    [Holes(typeof(WordsHoles))]
    ByNow,

    [Description("two")]
    Two,

    [Description("three")]
    Three,

    [Description("four")]
    Four,

    [Description("five")]
    Five
}
