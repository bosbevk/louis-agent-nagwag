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
        say "somebody" with those clothes, and that it may be different people when the events differ.
        {Framed}
        """)]
    [Holes(typeof(OpenedPhotosHoles))]
    Opened,

    [Description("""
        The words asked for fit no photo of that time, so the photos of the time alone were handed to the person's
        screen, each under its day and time. Say that these are of that time, and what was read on them. Don't say that
        they show who was asked for, and don't ask if they want to see them.
        {Framed}
        """)]
    [Holes(typeof(OpenedPhotosHoles))]
    OpenedByTime,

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
        Photos that fit too and weren't opened: {Count}. Moments of theirs that aren't shown: {Moments}. The program
        tells the person so itself, so don't. Another day or time shows others.
        """)]
    [Holes(typeof(MorePhotosHoles))]
    More,

    [Description("""
        Garments with another name that were taken along: {Garments}. The program tells the person so itself, so don't.
        """)]
    [Holes(typeof(OtherNamesHoles))]
    OtherNames,

    [Description("""
        No kept photo fits all that they asked for, so none was opened. These have the clothes or the colour alone. Say
        that you found nobody like that, then who you did find, with their clothes and the time from the list. Ask if
        they want to see it, and open it by its event and number when they do.
        {Framed}
        """)]
    [Holes(typeof(OpenedPhotosHoles))]
    Near,

    [Description("No kept photo fits. That never means that nobody was there.")]
    NoneFound,

    [Description("No kept photo has that event and number. ReadEvent gives the numbers there are.")]
    NoSuchPhoto,

    [Description("""
        Tell the person too how many photos of that time were never read in full and can't be found by words: {Count}.
        """)]
    [Holes(typeof(HowManyHoles))]
    NotRead,

    [Description("Tell the person too how many photos of that time were lost: {Count} or more.")]
    [Holes(typeof(HowManyHoles))]
    Lost,

    [Description("Events or photos that couldn't be read now, and may fit too: {Count}.")]
    [Holes(typeof(HowManyHoles))]
    Unreadable
}
