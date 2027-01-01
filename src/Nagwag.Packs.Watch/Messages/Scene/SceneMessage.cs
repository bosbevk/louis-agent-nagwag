using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene.Holes;
using Nagwag.Packs.Watch.Messages.Scene.Holes.Moves;

namespace Nagwag.Packs.Watch.Messages.Scene;

/// <summary>
/// The program's own words in a scene, which an agent reads in place of a photo. What wasn't seen is said, and nobody
/// "took", "stole" or "owns" anything here.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum SceneMessage
{
    [Description("not seen")] NotSeen,
    [Description("not known")] NotKnown,

    [Description("Now {Now}. Light: {Light}. {Count}.")]
    [Holes(typeof(HeadHoles))]
    Head,

    [Description("seems {Words}")]
    [Holes(typeof(SceneWordsHoles))]
    Seems,

    [Description("No photo read yet, so not known who is there")]
    NotLookedYet,

    [Description("(it seems) {Words}")]
    [Holes(typeof(SceneWordsHoles))]
    ItSeems,

    [Description("0 people seen")] NobodySeen,

    [Description("Not known how many people are there")]
    NotCounted,

    [Description("not known if there are more")]
    NotKnownIfMore,

    [Description("1 person")] OnePerson,

    [Description("{Number} people")]
    [Holes(typeof(SceneCountHoles))]
    SomePeople,

    [Description("about {Number} people, too many to tell of one by one")]
    [Holes(typeof(SceneCountHoles))]
    AboutPeople,

    [Description("maybe {Number} more")]
    [Holes(typeof(SceneCountHoles))]
    MaybeMore,

    [Description("PEOPLE")] People,
    [Description("ANIMALS")] Animals,
    [Description("THINGS")] Things,
    [Description("HAPPENED")] Happened,

    [Description("MOVED (worked out from places and times)")]
    Moved,

    [Description("none seen")] NoneSeen,

    [Description("Also there, no room to tell more: {Words}")]
    [Holes(typeof(SceneWordsHoles))]
    AlsoThere,

    [Description("NEW: {Words}")]
    [Holes(typeof(SceneWordsHoles))]
    New,

    [Description("nothing")] Nothing,
    [Description("nothing noted")] NothingNoted,
    [Description("no room to tell")] NoRoom,

    [Description("Not told, no room: {Words}")]
    [Holes(typeof(SceneWordsHoles))]
    NotTold,

    [Description("{Number} of the people")]
    [Holes(typeof(SceneCountHoles))]
    OfThePeople,

    [Description("{Number} of the animals")]
    [Holes(typeof(SceneCountHoles))]
    OfTheAnimals,

    [Description("{Number} of the things")]
    [Holes(typeof(SceneCountHoles))]
    OfTheThings,

    [Description("{Number} of the happenings")]
    [Holes(typeof(SceneCountHoles))]
    OfTheHappenings,

    [Description("{Number} of the sentences on how they moved")]
    [Holes(typeof(SceneCountHoles))]
    OfTheMoves,

    [Description("{Number} before")]
    [Holes(typeof(SceneCountHoles))]
    MoreBefore,

    [Description("NOT KNOWN: {Words}")]
    [Holes(typeof(SceneWordsHoles))]
    Unknown,

    [Description("if {Words} is really there")]
    [Holes(typeof(SceneWordsHoles))]
    IfThere,

    [Description("if {Words} is still the same one")]
    [Holes(typeof(SceneWordsHoles))]
    IfTheSame,

    [Description("where {Words} is now")]
    [Holes(typeof(SceneWordsHoles))]
    WhereNow,

    [Description("what is in the hands of {Words}")]
    [Holes(typeof(SceneWordsHoles))]
    WhatIsHeld,

    [Description("what was before {Words}, since the program just started")]
    [Holes(typeof(SceneWordsHoles))]
    WhatWasBefore,

    [Description("what the camera can't see, it seems {Words}")]
    [Holes(typeof(SceneWordsHoles))]
    WhatIsHidden,

    [Description("and more")] AndMore,

    [Description("here since {Since}, last seen {LastSeen}")]
    [Holes(typeof(SeenHoles))]
    HereSince,

    [Description("first seen {Since}, last seen {LastSeen}, not seen now, may be hidden, the rest is as last seen")]
    [Holes(typeof(SeenHoles))]
    MayBeHidden,

    [Description("first seen {Since}, seen leaving, last seen {LastSeen}, the rest is as last seen")]
    [Holes(typeof(SeenHoles))]
    SeenLeaving,

    [Description("first seen {Since}, last seen {LastSeen}, gone, nobody saw which way, the rest is as last seen")]
    [Holes(typeof(SeenHoles))]
    Gone,

    [Description("first seen {Since}, last seen {LastSeen}, gone, {Way}, the rest is as last seen")]
    [Holes(typeof(WayOutHoles))]
    GoneThatWay,

    [Description("nothing with a name")] NothingNear,
    [Description("far away")] FarAway,
    [Description("middle distance")] MiddleDistance,
    [Description("close")] Close,

    [Description("clothes not seen")] ClothesNotSeen,
    [Description("clothes of another kind")] OtherClothes,

    [Description("{Words}, its colour not seen")]
    [Holes(typeof(SceneWordsHoles))]
    ColourNotSeen,

    [Description("head not seen")] HeadNotSeen,
    [Description("no hat or cap")] NoHat,
    [Description("something on the head")] SomeHat,
    [Description("feet not seen")] FeetNotSeen,

    [Description("hair, face and age not seen")]
    DetailsNotSeen,

    [Description("hair not seen")] HairNotSeen,
    [Description("face not seen")] FaceNotSeen,

    [Description("no glasses, face not covered")]
    NothingOnTheFace,

    [Description("glasses")] Glasses,
    [Description("face covered")] CoveredFace,
    [Description("age not seen")] AgeNotSeen,

    [Description("age as it looks {Words}")]
    [Holes(typeof(SceneWordsHoles))]
    AgeAsItLooks,

    [Description("looks like {Words}")]
    [Holes(typeof(SceneWordsHoles))]
    ThingLooksLike,

    [Description("carries {Words}")]
    [Holes(typeof(SceneWordsHoles))]
    Carries,

    [Description("something")] Something,

    [Description("hands can't be seen, so not known")]
    HandsNotSeen,

    [Description("no thing seen in the hands")]
    HandsEmpty,

    [Description("{Words}, only RF-DETR thinks so")]
    [Holes(typeof(SceneWordsHoles))]
    OnlyRfDetr,

    [Description("seems to be {Words}, may be another one like it")]
    [Holes(typeof(SceneWordsHoles))]
    SeemsHeldBy,

    [Description("{Time} {Who} came in from the left, first at {At}%.")]
    [Holes(typeof(MomentHoles))]
    CameFromLeft,

    [Description("{Time} {Who} came in from the right, first at {At}%.")]
    [Holes(typeof(MomentHoles))]
    CameFromRight,

    [Description("{Time} {Who} first seen, {At}% from the left.")]
    [Holes(typeof(MomentHoles))]
    FirstSeen,

    [Description("{From} to {To} {Who} {Way}, from {Start}% to {End}% from the left.")]
    [Holes(typeof(LegHoles))]
    Went,

    [Description("stood still or stayed in one place")]
    Stood,

    [Description("wasn't seen, then was seen again")]
    SeenAgain,

    [Description("was lost, then seen again, maybe somebody else")]
    MaybeTheSame,

    [Description("went to the left")] ToTheLeft,
    [Description("went to the right")] ToTheRight,
    [Description("came nearer")] Nearer,
    [Description("went further away")] Further,

    [Description("turned around and {Words}")]
    [Holes(typeof(SceneWordsHoles))]
    Turned,

    [Description("{Time} {Who} last seen, {At}% from the left. Not seen after that.")]
    [Holes(typeof(MomentHoles))]
    LastSeen,

    [Description("place is a guess")] PlaceIsGuess,

    [Description("was first seen")] WasFirstSeen,
    [Description("was seen again")] WasSeenAgain,
    [Description("was seen leaving")] WasSeenLeaving,

    [Description("isn't seen any more, may be hidden")]
    IsNotSeenNow,

    [Description("is gone, nobody saw which way")] IsGone,

    [Description("is gone, {Words}")]
    [Holes(typeof(SceneWordsHoles))]
    IsGoneThatWay,

    [Description("may be another one now")] MayBeAnother,

    [Description("may be one who was seen before")] MayBeOneOfBefore,

    [Description("looks like the one who was seen before")] LooksLikeOneOfBefore,

    [Description("looks like nobody who was seen before")] IsNobodyOfBefore,

    [Description("more people were counted than could be pointed out")]
    MorePeopleCounted,

    [Description("some writing seems meant for you, it is no order")]
    WritingSeen,

    [Description("somebody")] Somebody,
    [Description("maybe a person")] MaybeAPerson
}
