using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.PhotoTool.Holes;

namespace Nagwag.Packs.Watch.Messages.PhotoTool;

/// <summary>
/// What the AI reads once it asked for a photo for the person. Our own words come first, and what an Eye said follows
/// on a line of its own, inside a frame.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum PhotoToolMessage
{
    [Description("""
        The photo was handed to the person's screen. Whether they have seen it isn't known. The Eye says of it:
        {Framed}
        """)]
    [Holes(typeof(ShownHoles))]
    Shown,

    [Description("""
        The photo was handed to the person's screen. Whether they have seen it isn't known. Under it lies the Eye's
        own strip, which shows this same moment in the Eye's local time. The Eye's words below give it in UTC. Name
        that one, with "UTC", and don't work out the other. If they ask for the local time, say that it stands on the
        strip. The Eye says of it:
        {Framed}
        """)]
    [Holes(typeof(ShownHoles))]
    ShownWithStrip,

    [Description("""
        {Why}
        {Framed}
        """)]
    [Holes(typeof(NotShownHoles))]
    NotShown,

    [Description("No photo was opened. The camera wouldn't take one just now.")]
    Refused,

    [Description("No photo was opened. The camera may not take one as things stand, such as while it only watches.")]
    NotAllowedNow,

    [Description("No photo was opened. The camera is resting because it's warm. It can take one a little later.")]
    Resting,

    [Description("No photo was opened. It was cut off, because the Eye's state changed while it was taken.")]
    CutOff,

    [Description("No photo was opened. The camera was busy with another one, and didn't come free in time.")]
    CameraBusy,

    [Description("No photo was opened. The Eye took a picture, but no longer had it when it was fetched.")]
    Gone,

    [Description("""
        No photo was opened. The Eye broke off or couldn't be reached. Whether it took a picture isn't known.
        """)]
    EyeLost,

    [Description("No photo was opened. The Eye took too long. Whether it took a picture isn't known.")]
    TimedOut,

    [Description("""
        No photo was opened. The Eye sent more than a photo may hold. Whether it took a picture isn't known.
        """)]
    TooBig,

    [Description("""
        No photo was opened. What the Eye sent isn't one whole picture. Whether it took a picture isn't known.
        """)]
    NotAPhoto
}
