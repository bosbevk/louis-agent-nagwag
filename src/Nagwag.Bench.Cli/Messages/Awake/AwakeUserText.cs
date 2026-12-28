using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes;

namespace Nagwag.Bench.Cli.Messages.Awake;

/// <summary>What the person reads of the AI that is woken for what the sensors notice.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum AwakeUserText
{
    [Description("When the sensors notice something, one new picture goes to {Model} by itself, at most {Most} an " +
                 "hour, and it tells you what it is.")]
    [Holes(typeof(WakingHoles))]
    Wakes,

    [Description("When the sensors notice something, {Model} is woken by itself, but it can't look: " +
                 "Pictures:GoToClaude is off.")]
    [Holes(typeof(BlindWakingHoles))]
    WakesWithoutLooking,

    [Description("{At} The AI: {Said}")]
    [Holes(typeof(ToldHoles))]
    Told,

    [Description("{At} The AI: {Said} Want to see it? Type show me.")]
    [Holes(typeof(ToldHoles))]
    ToldWithPhoto,

    [Description("{At} The AI can't tell what it was: {Reason}.")]
    [Holes(typeof(NoLookHoles))]
    CantTell,

    [Description("{Reason} (\"{Said}\")")]
    [Holes(typeof(EyeSaidHoles))]
    EyeSaid,

    [Description("it has had its looks for this hour, and looks again when it may")]
    HourFull,

    [Description("you were busy in this chat")]
    PersonBusy,

    [Description("a real camera takes no photo by itself yet")]
    RealCamera,

    [Description("the Eye opened no event for this, and a photo by itself takes one")]
    NoEvent,

    [Description("the Eye gives one photo for each visit, and this one had its own")]
    UsedEvent,

    [Description("I can't reach the Eye")] EyeAway,

    [Description("the camera was busy")] CameraBusy,

    [Description("the Eye said no to a photo")]
    Refused,

    [Description("no photo came from the camera")]
    NoPhoto,

    [Description("the photo couldn't be read")]
    NotRead,

    [Description("it failed, or took too long")]
    AiFailed
}
