using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Room;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Outside;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling;

/// <summary>
/// The story of a visit in words: who is there and since when, what each did, and what the person was told. It holds
/// words of a model, so whoever sends it on puts it in a frame.
/// </summary>
/// <param name="tellTime">Writes a time as the person reads times.</param>
/// <param name="most">The most letters of it all.</param>
internal sealed class StoryTeller(Func<DateTimeOffset, string> tellTime, int most)
{
    /// <summary>The most letters of one thing the person was told.</summary>
    private const int MostOfOneLine = 200;

    /// <summary>
    /// How many steps of each are told, the most that fit, and fewer for those who went than for those who are there.
    /// </summary>
    private static readonly (int OfHere, int OfGone)[] Lengths = [(12, 12), (12, 4), (8, 2), (5, 1), (3, 0), (1, 0)];

    /// <summary>The story, with as many steps of each as there is room for.</summary>
    /// <param name="last">The last look; none before the first.</param>
    /// <param name="members">Everybody and everything of the visit.</param>
    /// <param name="changed">What stands open or changed, and since when; none when nothing does.</param>
    /// <param name="told">What the person was told, the oldest first.</param>
    public string Tell(RoomLook? last, IReadOnlyList<RoomMember> members, (DateTimeOffset At, string Words)? changed,
        IReadOnlyList<(DateTimeOffset At, string Said)> told)
    {
        if (last is null) return "";

        List<string> start = [Fill(RoomMessage.LastLook, last.At, CountWords.Tell(last.Reading.Count))];
        if (changed is { } open) start.Add(Fill(RoomMessage.OpenOrChanged, open.At, open.Words));
        if (last.Reading.CannotSee.Length > 0 && !last.Reading.WritingToYou)
        {
            var hidden = new WordsHoles(last.Reading.CannotSee);
            start.Add(MessageText.Format(RoomMessage.CannotSee, hidden));
        }

        List<RoomMember> here = [.. members.Where(IsHere).OrderBy(member => member.Since)];
        List<RoomMember> gone = [.. members.Where(member => !IsHere(member)).OrderBy(member => member.LastSeenAt)];
        List<string> end = [.. told.Select(one => Fill(RoomMessage.Noted, one.At, Shorten(one.Said)))];
        if (end.Count > 0) end.Insert(0, MessageText.Format(RoomMessage.Told));

        foreach (var (ofHere, ofGone) in Lengths)
        {
            var whole = Join([.. start, .. here.SelectMany(one => TellMember(one, ofHere)),
                .. gone.SelectMany(one => TellMember(one, ofGone)), .. end]);
            if (whole.Length <= most) return whole;
        }

        return TellWhatFits([.. start, .. here.SelectMany(one => TellMember(one, steps: 1))],
            [.. gone.AsEnumerable().Reverse().SelectMany(one => TellMember(one, steps: 0))]);

        static bool IsHere(RoomMember member) => member.Presence is Presence.Here;
    }

    /// <summary>Those who are there, and then as many of those who went as fit, the last one first.</summary>
    private string TellWhatFits(IReadOnlyList<string> here, IReadOnlyList<string> gone)
    {
        var leftOut = MessageText.Format(RoomMessage.LeftOut);
        var fits = new List<string>();
        var room = most - leftOut.Length - 1;
        foreach (var line in here.Concat(gone).TakeWhile(line => (room -= line.Length + 1) >= 0)) fits.Add(line);
        return Join([.. fits, leftOut]);
    }

    /// <summary>One of the visit, and under them the first thing they did and the newest.</summary>
    private IEnumerable<string> TellMember(RoomMember member, int steps)
    {
        var presence = member.Presence switch
        {
            Presence.Here => RoomMessage.HereSince,
            Presence.SeenLeaving => RoomMessage.LeftFirstSeen,
            _ => RoomMessage.GoneFirstSeen
        };
        var how = member.WayOut is { Length: > 0 } way
            ? MessageText.Format(RoomMessage.GoneThatWayFirstSeen, new WordsHoles(way))
            : MessageText.Format(presence);
        var line = new MemberHoles(member.Name.Tell(), how, tellTime(member.Since),
            tellTime(member.LastSeenAt));
        string[] known =
        [
            MessageText.Format(RoomMessage.Member, line), StateWords.Tell(member.Last),
            member.IsUnsure ? MessageText.Format(RoomMessage.MayBeAnother) : "",
            member.Missed > 0 ? MessageText.Format(RoomMessage.MissedForNow) : ""
        ];
        yield return string.Join(", ", known.Where(words => words.Length > 0));

        var first = member.Steps.Take(Math.Min(steps, 1));
        foreach (var step in first.Concat(member.Steps.Skip(1).TakeLast(Math.Max(steps - 1, 0))))
            yield return Fill(RoomMessage.Noted, step.At, StepWords.TellWithoutName(step));
    }

    private string Fill(RoomMessage message, DateTimeOffset at, string words)
    {
        var noted = new AtHoles(tellTime(at), words);
        return MessageText.Format(message, noted);
    }

    private static string Shorten(string said) =>
        OutsideWords.CountLetters(said) <= MostOfOneLine ? said : $"{OutsideWords.Clean(said, MostOfOneLine)}\u2026";

    private static string Join(IEnumerable<string> lines) => string.Join('\n', lines);
}
