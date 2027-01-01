using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Plain;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling;

/// <summary>
/// Who was last seen and when, for a question about now: "I last saw the woman in the blue dress at 07:29." It is of
/// then alone, and never that they are there.
/// </summary>
internal static class LastSeenWords
{
    /// <summary>The most people that are told one by one.</summary>
    private const int MostNamed = 3;

    /// <summary>The sentence; empty when nobody counts as there.</summary>
    /// <param name="members">Everybody and everything of the visit.</param>
    /// <param name="tellTime">Writes a time as the person reads times.</param>
    public static string Tell(IReadOnlyList<RoomMember> members, Func<DateTimeOffset, string> tellTime)
    {
        List<RoomMember> here = [.. members.Where(one => one.IsSomebodyHere)];
        if (here.Count == 0) return "";

        var at = here.Max(one => one.LastSeenAt);
        List<string> who = [.. here.Where(one => one.LastSeenAt == at).Select(Describe)];
        // Two who look the same would read as one.
        var isPlain = who.Count <= MostNamed && who.Distinct().Count() == who.Count;
        var several = new WordsHoles($"{who.Count}");
        var seen = new WithHoles(
            isPlain ? string.Join(" and ", who) : MessageText.Format(PlainMessage.People, several), tellTime(at));
        return MessageText.Format(PlainMessage.LastSaw, seen);
    }

    /// <summary>"The woman in the blue dress", or "a woman" when their clothes aren't known.</summary>
    private static string Describe(RoomMember one)
    {
        var what = new WordsHoles(one.Name.What);
        if (one.Last.Looks?.TellClothing() is not { Length: > 0 } worn) return MessageText.Format(PlainMessage.A, what);

        var clothes = new WordsHoles(worn);
        // "In black" says so by itself already.
        var dressed = worn.StartsWith("in ", StringComparison.Ordinal)
            ? worn
            : MessageText.Format(PlainMessage.InThe, clothes);
        var whole = new WithHoles(one.Name.What, dressed);
        return MessageText.Format(PlainMessage.TheDressed, whole);
    }
}
