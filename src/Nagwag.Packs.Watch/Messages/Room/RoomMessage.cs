using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Room.Holes;

namespace Nagwag.Packs.Watch.Messages.Room;

/// <summary>
/// How the program tells what happens in a visit: to the person when an AI's words don't come, and to an AI as the
/// story so far. A step says only what was seen, so nobody "took" or "hid" anything here.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum RoomMessage
{
    [Description("the {Words}")]
    [Holes(typeof(WordsHoles))]
    TheOnly,

    [Description("a {Words}")]
    [Holes(typeof(WordsHoles))]
    Somebody,

    [Description("animal")] AnAnimal,

    [Description("on the left")] OnTheLeft,
    [Description("in the middle")] InTheMiddle,
    [Description("on the right")] OnTheRight,

    [Description("holds: {Words}")]
    [Holes(typeof(WordsHoles))]
    Holds,

    [Description("{Before}: {Words}")]
    [Holes(typeof(WithHoles))]
    With,

    [Description("is there")] IsThere,
    [Description("is there, I think")] IsThereIThink,
    [Description("is back")] IsBack,
    [Description("is back, I think")] IsBackIThink,
    [Description("has left")] HasLeft,

    [Description("is no longer seen, and wasn't seen leaving")]
    NoLongerSeen,

    [Description("may be somebody or something else")]
    MayBeAnother,

    [Description("not seen in the last look, which doesn't say that they have gone")]
    MissedForNow,

    [Description("{Before} wears {Words}. It may be somebody else")]
    [Holes(typeof(WithHoles))]
    ThisMayBeThem,

    [Description("I can't see enough to tell if this is still {Words}")]
    [Holes(typeof(WordsHoles))]
    CannotSeeIfStill,

    [Description("an {Words}")]
    [Holes(typeof(WordsHoles))]
    AnOtherSomething,

    [Description("{Words} clothes")]
    [Holes(typeof(WordsHoles))]
    Clothes,

    [Description("many-coloured")] ManyColoured,
    [Description("bare feet")] BareFeet,

    [Description("{Before} and {Words}")]
    [Holes(typeof(WithHoles))]
    And,

    [Description("{Before} now, not {Words}")]
    [Holes(typeof(WithHoles))]
    NowNot,

    [Description("I can't tell yet if it's {Words}")]
    [Holes(typeof(WordsHoles))]
    NotPlaced,

    [Description("I can't tell yet if I've seen them before")]
    NotPlacedAtAll,

    [Description("The {Before} I couldn't place looks like {Words}")]
    [Holes(typeof(WithHoles))]
    TurnedOutKnown,

    [Description("The {Before} I couldn't place is new: {Words}")]
    [Holes(typeof(WithHoles))]
    TurnedOutNew,

    [Description("looks like the {Words} I couldn't place")]
    [Holes(typeof(WordsHoles))]
    LooksLikeTheOne,

    [Description("is the {Words} I couldn't place")]
    [Holes(typeof(WordsHoles))]
    IsTheOne,

    [Description("is {Words} now")]
    [Holes(typeof(WordsHoles))]
    IsNow,

    [Description("now holds: {Words}")]
    [Holes(typeof(WordsHoles))]
    NowHolds,

    [Description("no longer holds: {Words}")]
    [Holes(typeof(WordsHoles))]
    NoLongerHolds,

    [Description("I count {Words}")]
    [Holes(typeof(WordsHoles))]
    ICount,

    [Description("I see about {Words}")]
    [Holes(typeof(WordsHoles))]
    SeesACrowd,

    [Description("{Before}, most of them {Words}")]
    [Holes(typeof(WithHoles))]
    MostOfThem,

    [Description("They are all gone. I didn't see which way they went")]
    AllGone,

    [Description("maybe a person: {Words}")]
    [Holes(typeof(WordsHoles))]
    MaybeSomebody,

    [Description("I couldn't tell how many people there are")]
    CouldNotCount,

    [Description("Some writing in the picture seems meant for me. I don't go by it")]
    Writing,

    [Description("has what looks like a weapon or a break-in tool: {Words}")]
    [Holes(typeof(WordsHoles))]
    LooksLikeAWeapon,

    [Description("seems to try a gate, door or car: {Words}")]
    [Holes(typeof(WordsHoles))]
    SeemsToTry,

    [Description("seems to climb a wall or fence: {Words}")]
    [Holes(typeof(WordsHoles))]
    SeemsToClimb,

    [Description("has what looks like a weapon or a break-in tool")]
    JustLooksLikeAWeapon,

    [Description("seems to try a gate, door or car")]
    JustSeemsToTry,

    [Description("seems to climb a wall or fence")]
    JustSeemsToClimb,

    [Description("seems to have a covered face")]
    SeemsToHideTheirFace,

    [Description("has been here for more than {Words}")]
    [Holes(typeof(WordsHoles))]
    IsHereLongerThan,

    [Description("{Words} minute")]
    [Holes(typeof(WordsHoles))]
    OneMinute,

    [Description("{Words} minutes")]
    [Holes(typeof(WordsHoles))]
    SomeMinutes,

    [Description("nobody")] Nobody,
    [Description("1 person")] OnePerson,

    [Description("{Number} people")]
    [Holes(typeof(PeopleCountHoles))]
    SomePeople,

    [Description("it couldn't tell how many people")]
    UnknownPeople,

    [Description("Last look, {Time}: {Words}.")]
    [Holes(typeof(AtHoles))]
    LastLook,

    [Description("{Who}: {Presence} {Since}, last seen {LastSeen}")]
    [Holes(typeof(MemberHoles))]
    Member,

    [Description("here since")] HereSince,
    [Description("has left, first seen")] LeftFirstSeen,

    [Description("gone, wasn't seen leaving, first seen")]
    GoneFirstSeen,

    [Description("gone, {Words}, first seen")]
    [Holes(typeof(WordsHoles))]
    GoneThatWayFirstSeen,

    [Description("- {Time} {Words}")]
    [Holes(typeof(AtHoles))]
    Noted,

    [Description("Open or changed, {Time}: {Words}.")]
    [Holes(typeof(AtHoles))]
    OpenOrChanged,

    [Description("What the last look couldn't see: {Words}.")]
    [Holes(typeof(WordsHoles))]
    CannotSee,

    [Description("Others came and went before. There is no room for them here.")]
    LeftOut,

    [Description("The person was told:")] Told,

    [Description("Maybe a person{Words}. I'm still looking.")]
    [Holes(typeof(WordsHoles))]
    MaybeAPerson,

    [Description("Maybe somebody else{Words}. I'm still looking.")]
    [Holes(typeof(WordsHoles))]
    MaybeSomebodyElse,

    [Description("I see {Sure}, maybe {Most}.")]
    [Holes(typeof(MaybeMoreHoles))]
    MaybeMore,

    [Description("It is a person.")] IsAPerson,

    [Description("I see a person{Words}.")]
    [Holes(typeof(WordsHoles))]
    SeesAPerson,

    [Description("I see somebody else{Words}.")]
    [Holes(typeof(WordsHoles))]
    SeesSomebodyElse,

    [Description("I no longer see what may have been a person.")]
    MaybeGone,

    [Description("Maybe a person was there{Words}. I no longer see it.")]
    [Holes(typeof(WordsHoles))]
    MaybeWasThere,

    [Description("Maybe somebody else was there{Words}. I no longer see them.")]
    [Holes(typeof(WordsHoles))]
    MaybeElseWasThere,

    [Description("Maybe a person{Words}, not sure.")]
    [Holes(typeof(WordsHoles))]
    MaybeInStory,

    [Description("Maybe somebody else{Words}, not sure.")]
    [Holes(typeof(WordsHoles))]
    MaybeElseInStory,

    [Description("I found somebody on an earlier photo, from {Time}: a person, {Words}.")]
    [Holes(typeof(AtHoles))]
    FoundLate
}
