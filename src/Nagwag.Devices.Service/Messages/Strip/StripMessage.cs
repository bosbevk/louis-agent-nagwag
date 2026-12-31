using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Strip.Holes;

namespace Nagwag.Devices.Service.Messages.Strip;

/// <summary>
/// What the device logs about the strip under its photos: why photos come without one, and that they have it again.
/// Nothing in it tells of a picture or of when it was taken.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum StripMessage
{
    [Description("A photo came without its strip: the drawing took too long.")]
    TooLate,

    [Description("A photo came without its strip: the photo itself took too long to leave time for one.")]
    NoTimeLeft,

    [Description("A photo came without its strip: the photo is too large for one.")]
    PhotoTooLarge,

    [Description("A photo came without its strip: the strip made the picture larger than it may be.")]
    PictureTooLarge,

    [Description("A photo came without its strip: it isn't of the kind a strip can be joined to.")]
    UnknownPhoto,

    [Description("A photo came without its strip: the drawing failed with {Error}.")]
    [Holes(typeof(StripFailedHoles))]
    Failed,

    [Description("""
        Photos come without their strip: this computer doesn't know the time zone in the settings,
        Device:TimeZone. Give its name in the IANA list, such as Africa/Johannesburg, and start again.
        """)]
    ZoneUnknown,

    [Description("Photos have their strip again.")]
    WorksAgain,

    [Description("""
        The strip's drawing was warmed up on made-up pictures nobody gets: {Count} drawn, the first in {First} ms, the
        last in {Last} ms.
        """)]
    [Holes(typeof(WarmedUpHoles))]
    WarmedUp,

    [Description("""
        The strip's drawing couldn't be warmed up on a made-up picture: {Error}. The first photos of a watch may be slow
        to get theirs, and nothing else changes.
        """)]
    [Holes(typeof(WarmUpFailedHoles))]
    WarmUpFailed,

    [Description("""
        The strip of a watch's photo took {Took} ms. Since the start {Drawn} of them got one, and {Lost} were lost for
        want of one.
        """)]
    [Holes(typeof(WatchStripTookHoles))]
    WatchStripTook
}
