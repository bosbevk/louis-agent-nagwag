using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.EventTool.Holes;
using Nagwag.Packs.Watch.Messages.EventTool.Holes.Finding;

namespace Nagwag.Packs.Watch.Messages.EventTool;

/// <summary>
/// What the AI reads once it looked something up in the kept events. Our own words come first, and what was read and
/// told follows inside a frame.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum EventToolMessage
{
    [Description("""
It is {Now} now. Kept events that fit: {Count}, the newest first. This is page {Page} of {Pages}. Each line starts with
the event's name.
{Framed}
""")]
    [Holes(typeof(FoundHoles))]
    Found,

    [Description("In short, in the order they happened: {Events}")]
    [Holes(typeof(InShortHoles))]
    InShort,

    [Description("""
No kept event fits. It is {Now} now. That never means that nobody was there: old events are cleared away, and not every
photo was read.
""")]
    [Holes(typeof(NoneFoundHoles))]
    NoneFound,

    [Description("""
Nothing fits all that they asked for. These have the clothes or the colour alone. Say that you found nobody like that,
then who you did find, with their clothes and the time from the list.
{Framed}
""")]
    [Holes(typeof(NearHoles))]
    Near,

    [Description("Events that couldn't be read now, and may fit too: {Count}.")]
    [Holes(typeof(HowManyHoles))]
    SomeUnreadable,

    [Description("""
Nobody is looked for by origin or skin, so the entries with such words were left out.
Say that this goes by clothes only.
""")]
    ByClothesOnly,

    [Description("""
Events that aren't listed because not every photo of them was kept, read and counted, so whether somebody was there
isn't known: {Count}.
""")]
    [Holes(typeof(HowManyHoles))]
    NobodyCounted,

    [Description("""
This is page {Page} of {Pages} of that event, with the person's own times. It is what was read and told then. It can be
wrong, and somebody dressed alike may be somebody else. What isn't in it wasn't kept, so say that and never guess it.
{Framed}
""")]
    [Holes(typeof(WhatWasReadHoles))]
    WhatWasRead,

    [Description("Nothing was looked up. Write a day as today, last night or 2026-12-31, and a time as 18:05.")]
    NoSuchTime,

    [Description("No kept event has that name. FindEvents gives the names there are.")]
    NoSuchEvent,

    [Description("That can't be read now, so say that you can't tell. It never means that nothing happened.")]
    CantBeRead,

    [Description("No drawing that you may read is kept with that event. Read it without the drawing.")]
    NoDrawing,

    [Description("No events are kept here, so nothing can be looked up.")]
    NothingKept
}
