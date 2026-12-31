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

    [Description("A moment earlier: {Said}")]
    [Holes(typeof(SawMoreHoles))]
    Earlier,

    [Description("{Said} I saw more than this. Ask me.")]
    [Holes(typeof(SawMoreHoles))]
    SawMore,

    [Description("{Before} and {Last}")]
    [Holes(typeof(LastOfHoles))]
    AndLast,

    [Description("{At}  {Reason}")]
    [Holes(typeof(NoLookHoles))]
    CantTell,

    [Description("I can't look any more: the AI's credit is used up or its limit is reached. The sensors still " +
                 "notice. I try again when something moves.")]
    NoCredit,

    [Description("I still can't look, since {Since}: the AI's credit is used up or its limit is reached.")]
    [Holes(typeof(StillNoCreditHoles))]
    StillNoCredit,

    [Description("I can look again: the AI takes my photos again.")]
    CreditBack,

    [Description("We were busy here, so I didn't look. Have a look yourself.")]
    PersonBusy,

    [Description("I can't reach the Eye. Check that it's on.")]
    EyeAway,

    [Description("The camera was busy, so I didn't see it. Have a look yourself.")]
    CameraBusy,

    [Description("I couldn't take a photo just now.")]
    Refused,

    [Description("No photo came. Check the camera.")]
    NoPhoto,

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
    SeesAgain
}
