using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Naming;

namespace Nagwag.Bench.Cli.Messages.Awake;

/// <summary>What the person reads of the AI that is woken for what the sensors notice.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum AwakeUserText
{
    [Description("{At}  {Said}")]
    [Holes(typeof(ToldHoles))]
    Told,

    [Description("{At}  {Said} Want to see it?")]
    [Holes(typeof(ToldHoles))]
    ToldWithPhoto,

    [Description("I see somebody.")]
    SeesSomebody,

    [Description("I see more than one person.")]
    SeesMore,

    [Description("I see {People}.")]
    [Holes(typeof(NamedHoles))]
    SeesNamed,

    [Description("somebody who looks like {Name}")]
    [Holes(typeof(LooksLikeHoles))]
    LooksLike,

    [Description("{Said} Looks like {Name} again.")]
    [Holes(typeof(LooksLikeAgainHoles))]
    LooksLikeAgain,

    [Description("{Said} I also see {People}.")]
    [Holes(typeof(AlsoSeesHoles))]
    AlsoSees,

    [Description("{Said} Some others only look like people of before.")]
    [Holes(typeof(SawMoreHoles))]
    OthersLookLike,

    [Description("{Said} I saw more than this. Ask me.")]
    [Holes(typeof(SawMoreHoles))]
    SawMore,

    [Description("{Before} and {Last}")]
    [Holes(typeof(LastOfHoles))]
    AndLast,

    [Description("{At}  {Reason}")]
    [Holes(typeof(NoLookHoles))]
    CantTell,

    [Description("I've stopped looking: I've looked as much as I may in 24 hours. The sensors still notice.")]
    DayFull,

    [Description("I've used most of the looking I may do in 24 hours.")]
    DayNearlyFull,

    [Description("I can't look any more, the credit is used up.")]
    NoCredit,

    [Description("I can look again: there is credit.")]
    CreditBack,

    [Description("We were busy here, so I didn't look. Have a look yourself.")]
    PersonBusy,

    [Description("I can't reach the Eye.")]
    EyeAway,

    [Description("Check that it's on.")]
    CheckEye,

    [Description("The camera was busy, so I didn't see it. Have a look yourself.")]
    CameraBusy,

    [Description("I couldn't take a photo just now.")]
    Refused,

    [Description("No photo came.")]
    NoPhoto,

    [Description("I couldn't reach the Eye, so I have no photo.")]
    NoAnswer,

    [Description("The photo got lost on the way.")]
    PhotoLost,

    [Description("I can't look. Have a look yourself.")]
    CannotLook,

    [Description("I couldn't make out the photo.")]
    NotRead,

    [Description("I couldn't tell what it was.")]
    AiFailed,

    [Description("I looked, but my answer didn't come through.")]
    AnswerLost,

    [Description("I'm too slow with this photo.")]
    TooSlow,

    [Description("I'm trying again.")]
    TriesAgain,

    [Description("Have a look yourself.")]
    LookYourself,

    [Description("I can see again.")]
    SeesAgain,

    [Holes(typeof(MissedAtHoles))]
    [Description("Something moved at {At}, and I couldn't look then.")]
    MissedThen,

    [Description("I looked when the Eye was back and saw nobody.")]
    NobodyByThen
}
