using System.ComponentModel;
using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Abstractions.Packs;
using LouisAgent.Abstractions.Tools;
using Nagwag.Packs.Watch.Messages.EventTool;
using Nagwag.Packs.Watch.Messages.EventTool.Holes;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;

/// <summary>
/// The tools that look things up in the events kept on this computer. They change nothing, and their answers are words
/// alone, never a photo.
/// </summary>
/// <param name="findEvents">Gives what was kept; none where nothing is.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class EventTools(Func<IKeptEvents?> findEvents)
{
    /// <summary>The toolset with both, under this name.</summary>
    internal static PackToolset MakeSet(string name, Func<IKeptEvents?> findEvents) =>
        new(name, "Finds and reads the events kept on this computer", Skill: null, MissingSettings: _ => [],
            CreateTools: _ => [new EventTools(findEvents)], ToolTypes: [typeof(EventTools)]);

    // Each method's name is the tool's, and the AI knows it by that, so none has Async at its end.

    /// <summary>Finds kept events by when they were and by what was read or told.</summary>
    [Description("""
        Finds events you kept on this computer, also from before this chat: when each was, how many photos it has, how
        many people were seen and what was told. Call it for anything that happened earlier and that this chat doesn't
        hold. Leave out what they didn't say. Take the day from the date of today, never guess it. The newest is first.
        """)]
    [ToolEffect(ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    public async Task<string> FindEvents(
        [Description("The day, as 2026-12-31. Leave it out for every day that is kept.")]
        string day = "",
        [Description("The time of day to start from, as 18:05.")]
        string from = "",
        [Description("The time of day to end with, as 23:30. One before the start is on the next day.")]
        string to = "",
        [Description("""
            Words of what was seen or told, such as "blue shirt". An event fits when any one of them is in it, each with
            all of its words. So give the near ones too, such as "dark blue shirt", "blue jacket" and "blue hoodie".
            """)]
        string[]? words = null,
        [Description("With for events somebody was seen in, Without for those where nobody was seen, else Any.")]
        PeopleWanted people = PeopleWanted.Any,
        [Description("Which page of the answer.")]
        int page = 1, CancellationToken cancellationToken = default)
    {
        if (findEvents() is not { } events) return MessageText.Format(EventToolMessage.NothingKept);
        if (!EventSearch.TryParse(day, from, to, words ?? [], people, out var search))
            return MessageText.Format(EventToolMessage.NoSuchTime);

        // On a thread of its own, since a slow disk would hold up the chat.
        var found = await Task.Run(() => events.Find(search, cancellationToken), cancellationToken);
        return found.How is EventLookUp.Read
            ? string.Join('\n', TellFound(found, page))
            : MessageText.Format(EventToolMessage.CantBeRead);
    }

    /// <summary>Reads all that was kept of one event, or the drawing of its scene.</summary>
    [Description("""
        Reads one kept event: the sensors that noticed it, each photo's time with what was found and read on it, such as
        clothes, hands, place and movement, what the person was told, what was doubted, the photos that were lost, and
        the scene. A long one comes in pages. It gives words, never a photo.
        """)]
    [ToolEffect(ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    public async Task<string> ReadEvent(
        [Description("The event's name as FindEvents gives it, such as 2027-03-14 21-05-30.")]
        string name,
        [Description("""
            True for the simple drawing of the scene, as SVG, in place of the words. Only when they ask for the drawing,
            or when you need to see how things stood.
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
    private static IEnumerable<string> TellFound(EventLines found, int page)
    {
        var cut = EventPages.Cut(found.Lines, page);
        var fits = new FoundHoles(found.Lines.Count, cut.Page, cut.Pages, Frame(nameof(FindEvents), cut.Text));
        yield return found.Lines.Count == 0
            ? MessageText.Format(EventToolMessage.NoneFound)
            : MessageText.Format(EventToolMessage.Found, fits);

        var unreadable = new HowManyHoles(found.Unreadable);
        if (found.Unreadable > 0) yield return MessageText.Format(EventToolMessage.SomeUnreadable, unreadable);
        var notCounted = new HowManyHoles(found.NobodyCounted);
        if (found.NobodyCounted > 0) yield return MessageText.Format(EventToolMessage.NobodyCounted, notCounted);
    }

    /// <summary>These words in the frame that marks them as not ours to obey.</summary>
    private static string Frame(string tool, string words) =>
        new OutsideText(new OutsideSource(OutsideSourceKind.ToolResult, tool), words).Framed();
}
