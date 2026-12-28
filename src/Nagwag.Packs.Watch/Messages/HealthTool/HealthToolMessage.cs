using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.HealthTool.Holes;

namespace Nagwag.Packs.Watch.Messages.HealthTool;

/// <summary>
/// What the AI reads once it asked how the Eye is. All of it is our own words, and a chip with no number is never told
/// as a cool one.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum HealthToolMessage
{
    [Description("Broken: {Parts}.")]
    [Holes(typeof(PartNamesHoles))]
    Broken,

    [Description("Working less well: {Parts}.")]
    [Holes(typeof(PartNamesHoles))]
    WorkingLessWell,

    [Description("Not seen now: {Parts}.")]
    [Holes(typeof(PartNamesHoles))]
    NotSeen,

    [Description("Working: {Parts}.")]
    [Holes(typeof(PartNamesHoles))]
    Working,

    [Description("{Part} ({Reason})")]
    [Holes(typeof(PartWithReasonHoles))]
    PartWithReason,

    [Description("Pretend, so nothing real happens there: {Parts}.")]
    [Holes(typeof(PartNamesHoles))]
    Pretend,

    [Description("No part of it is pretend.")]
    NonePretend,

    [Description("The Eye's state is {State}.")]
    [Holes(typeof(EyeStateHoles))]
    State,

    [Description("Its switch for a photo while it watches is on.")]
    PhotoSwitchOn,

    [Description("Its switch for a photo while it watches is off.")]
    PhotoSwitchOff,

    [Description("The chip in the Eye's computer: {Celsius} °C, read {Seconds} s ago.")]
    [Holes(typeof(PiReadHoles))]
    PiRead,

    [Description("""
        The chip in the Eye's computer: no number, since it can't be read.
        That doesn't mean that it is hot, or that it is cool.
        """)]
    PiUnreadable,

    [Description("The Eye counts that chip warm from {WarmFrom} °C and too hot from {StopFrom} °C.")]
    [Holes(typeof(ChipLimitsHoles))]
    ChipLimits,

    [Description("The Eye doesn't say what it counts as warm or too hot, so don't call that number high or low.")]
    NoChipLimits,

    [Description("The camera takes fewer photos: {Reason}.")]
    [Holes(typeof(ReasonHoles))]
    CameraSlowed,

    [Description("The camera takes no photos: {Reason}.")]
    [Holes(typeof(ReasonHoles))]
    CameraStopped,

    [Description("This program looks by itself when a sensor notices something.")]
    Watches,

    [Description("This program doesn't look by itself now, so don't say that you are watching.")]
    DoesNotWatch,

    [Description("""
        This program doesn't look by itself now, since they asked for quiet. It does again once they type `listen`.
        So don't say that you are watching.
        """)]
    Quiet,

    [Description("""
        The Eye didn't answer, or its answer couldn't be read, so how it is now isn't known.
        Don't say anything of it from before.
        """)]
    NoAnswer
}
