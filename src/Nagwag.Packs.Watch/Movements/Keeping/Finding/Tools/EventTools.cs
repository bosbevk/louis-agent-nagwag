using System.ComponentModel;
using System.Globalization;
using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Abstractions.Packs;
using LouisAgent.Abstractions.Tools;
using Nagwag.Packs.Watch.Messages.EventTool;
using Nagwag.Packs.Watch.Messages.EventTool.Holes;
using Nagwag.Packs.Watch.Messages.EventTool.Holes.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Spotting;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;

/// <summary>
/// The tools that look things up in the events kept on this computer. They change nothing, and their answers are words
/// alone, never a photo.
/// </summary>
/// <param name="findEvents">Gives what was kept; none where nothing is.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class EventTools(Func<IKeptEvents?> findEvents)
{
    /// <summary>The names of these tools and of the one that opens kept photos. None of them needs the Eye.</summary>
    public static IReadOnlyList<string> Names { get; } =
        [nameof(FindEvents), nameof(ReadEvent), nameof(KeptPhotoTools.ShowKeptPhotos)];

    /// <summary>The time, and the person's own day, for "today" and "last night".</summary>
    internal TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <summary>The toolset with both, and the one that opens kept photos, under this name.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="findKeeper">Gives what keeps the photos; none until it does.</param>
    /// <param name="opener">What opens a photo for the person.</param>
    /// <param name="findMessage">Which message of theirs is being answered; none when nobody says.</param>
    /// <param name="keepForQuestion">Whether they may ask about a photo they opened.</param>
    /// <param name="clock">The time, and the person's own day.</param>
    /// <param name="findFinder">Gives what finds people and vehicles on a photo; none where nothing does.</param>
    internal static PackToolset MakeSet(string name, Func<IPhotoKeeper?> findKeeper, PhotoOpener opener,
        Func<string?>? findMessage, bool keepForQuestion, TimeProvider clock, Func<ISpotter?> findFinder) =>
        new(name, "Finds and reads the events kept on this computer, and opens their photos for the person",
            Skill: null, MissingSettings: _ => [],
            CreateTools: _ =>
            [
                new EventTools(() => findKeeper()?.Events) { Clock = clock },
                new KeptPhotoTools(() => findKeeper()?.Pictures, opener, findMessage ?? (() => null))
                {
                    KeepForQuestion = keepForQuestion,
                    Clock = clock,
                    Late = findFinder() is { } finder ? new LateLook(finder, clock) : null
                }
            ],
            ToolTypes: [typeof(EventTools), typeof(KeptPhotoTools)]);

    // Each method's name is the tool's, and the AI knows it by that, so none has Async at its end.

    /// <summary>Finds kept events by when they were and by what was read or told.</summary>
    [Description("""
        Your record of earlier events, today's and those from before this chat, the newest first: when, how many photos
        and people, and what was told. Call it for "what happened today?" or "was anybody here last night?", before you
        say that you don't know. Leave out what they didn't say.
        """)]
    [ToolEffect(ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    public async Task<string> FindEvents(
        [Description("today, yesterday, last night or a date as 2026-12-31. Leave it out for every day that is kept.")]
        string day = "",
        [Description("The time of day to start from, as 18:05.")]
        string from = "",
        [Description("The time of day to end with, as 23:30. One before the start is on the next day.")]
        string to = "",
        [Description("""
            Words of what was seen or told. One of these fits when all its words are there, and any one is enough. So
            give the near ones too, such as "blue shirt", "blue jacket" and "blue hoodie".
            """)]
        string[]? words = null,
        [Description("With for events somebody was seen in, Without for those where nobody was seen, else Any.")]
        PeopleWanted people = PeopleWanted.Any,
        [Description("Which page of the answer.")]
        int page = 1, CancellationToken cancellationToken = default)
    {
        if (findEvents() is not { } events) return MessageText.Format(EventToolMessage.NothingKept);
        if (!EventSearch.TryParse((day, from, to), words ?? [], people, Clock.GetLocalNow().DateTime, out var search))
            return MessageText.Format(EventToolMessage.NoSuchTime);
        if (search.IsOnlyOfOrigin) return MessageText.Format(EventToolMessage.ByClothesOnly);

        // On a thread of its own, since a slow disk would hold up the chat.
        var found = await Task.Run(() => events.Find(search, cancellationToken), cancellationToken);
        if (found.How is not EventLookUp.Read) return MessageText.Format(EventToolMessage.CantBeRead);

        var near = found.Lines.Count == 0 ? await Task.Run(FindNear, cancellationToken) : null;
        return LeftOutWords.AddTo(string.Join('\n', TellFound(found, near, page)), search);

        // What fits in part, the nearest there is.
        EventLines? FindNear() => search.Loosen().Select(looser => events.Find(looser, cancellationToken))
            .FirstOrDefault(some => some.Lines.Count > 0);
    }

    /// <summary>Reads all that was kept of one event, or the drawing of its scene.</summary>
    [Description("""
        Reads one kept event: its sensors, each photo's number and time with what was read on it, such as clothes, hands
        and movement, what the person was told, what was doubted or lost, and the scene. It gives words, never a photo.
        """)]
    [ToolEffect(ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    public async Task<string> ReadEvent(
        [Description("The event's name as FindEvents gives it, such as 2027-03-14 21-05-30.")]
        string name,
        [Description("""
            True for the scene's simple drawing, as SVG, in place of the words. Only when they ask for it, or you need
            to see how things stood.
            """)]
        bool drawing = false,
        [Description("Which page of the answer.")]
        int page = 1, CancellationToken cancellationToken = default)
    {
        if (findEvents() is not { } events) return MessageText.Format(EventToolMessage.NothingKept);

        var read = await Task.Run(() => events.Read(name, drawing, cancellationToken), cancellationToken);
        if (read.How is not EventLookUp.Read)
        {
            return MessageText.Format(read.How switch
            {
                EventLookUp.NoSuchEvent => EventToolMessage.NoSuchEvent,
                EventLookUp.NoDrawing => EventToolMessage.NoDrawing,
                _ => EventToolMessage.CantBeRead
            });
        }

        var cut = EventPages.Cut(read.Lines, page);
        var whole = new WhatWasReadHoles(cut.Page, cut.Pages, Frame(nameof(ReadEvent), cut.Text));
        return MessageText.Format(EventToolMessage.WhatWasRead, whole);
    }

    /// <summary>The events that were found, and how many more there may be.</summary>
    /// <param name="found">Those that fit.</param>
    /// <param name="near">Those that fit in part, when none fits whole; none when there is nothing like it.</param>
    /// <param name="page">Which page of them.</param>
    private IEnumerable<string> TellFound(EventLines found, EventLines? near, int page)
    {
        var lines = near?.Lines ?? found.Lines;
        var cut = EventPages.Cut(lines, page);
        var isFirst = found.Brief is not null && cut.Page == 1;
        var framed = Frame(nameof(FindEvents), isFirst ? $"{InShort.Write(found.Brief!)}\n{cut.Text}" : cut.Text);
        var now = Clock.GetLocalNow().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        var fits = new FoundHoles(lines.Count, cut.Page, cut.Pages, now, framed);
        var inPart = new NearHoles(framed);
        var none = new NoneFoundHoles(now);
        yield return (lines.Count, near) switch
        {
            (0, _) => MessageText.Format(EventToolMessage.NoneFound, none),
            (_, null) => MessageText.Format(EventToolMessage.Found, fits),
            _ => MessageText.Format(EventToolMessage.Near, inPart)
        };

        var unreadable = new HowManyHoles(found.Unreadable);
        if (found.Unreadable > 0) yield return MessageText.Format(EventToolMessage.SomeUnreadable, unreadable);
        var notCounted = new HowManyHoles(found.NobodyCounted);
        if (found.NobodyCounted > 0) yield return MessageText.Format(EventToolMessage.NobodyCounted, notCounted);
    }

    /// <summary>These words in the frame that marks them as not ours to obey.</summary>
    private static string Frame(string tool, string words) =>
        new OutsideText(new OutsideSource(OutsideSourceKind.ToolResult, tool), words).Framed();
}
