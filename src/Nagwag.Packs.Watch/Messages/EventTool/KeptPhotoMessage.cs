using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.EventTool.Holes;

namespace Nagwag.Packs.Watch.Messages.EventTool;

/// <summary>
/// What the AI reads once it asked for kept photos. Our own words come first, and what was read on the photos follows
/// inside a frame.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum KeptPhotoMessage
{
    [Description("""
        These photos were handed to the person's screen, each under its day and time, so don't ask if they want to see
        them. Whether they have isn't known. They were found by what was read then, never by a face:
        say "somebody in a blue shirt", and that it may be different people when the events differ.
        {Framed}
        """)]
    [Holes(typeof(OpenedPhotosHoles))]
    Opened,

    [Description("""
        These photos were opened for this message already, so they weren't opened again.
        {Framed}
        """)]
    [Holes(typeof(OpenedPhotosHoles))]
    OpenAlready,

    [Description("""
        These photos fit, but they couldn't be opened on this computer. Don't take a new one in their place.
        {Framed}
        """)]
    [Holes(typeof(OpenedPhotosHoles))]
    NotOpened,

    [Description("{At}, event {Event}, photo {Number}")]
    [Holes(typeof(WhichPhotoHoles))]
    Which,

    [Description("Not everybody who was read there has a box on it.")]
    SomebodyUnmarked,

    [Description("""
        Photos that fit too and weren't opened: {Count}. Moments of theirs that aren't shown: {Moments}. Say so. Another
        day or time shows others.
        """)]
    [Holes(typeof(MorePhotosHoles))]
    More,

    [Description("""
        No kept photo fits all that they asked for, so none was opened. These have the clothes or the colour alone. Say
        that you found nobody like that, then who you did find and when, such as "I found nobody like that, but a woman
        in a blue jacket at 04:32." Ask if they want to see it, and open it by its event and number when they do.
        {Framed}
        """)]
    [Holes(typeof(OpenedPhotosHoles))]
    Near,

    [Description("No kept photo fits. That never means that nobody was there.")]
    NoneFound,

    [Description("No kept photo has that event and number. ReadEvent gives the numbers there are.")]
    NoSuchPhoto,

    [Description("Photos of that time that were never read in full, so they can't be found by words: {Count}. Say so.")]
    [Holes(typeof(HowManyHoles))]
    NotRead,

    [Description("Photos of that time that were lost: {Count} or more. Say so.")]
    [Holes(typeof(HowManyHoles))]
    Lost,

    [Description("Events or photos that couldn't be read now, and may fit too: {Count}.")]
    [Holes(typeof(HowManyHoles))]
    Unreadable
}
