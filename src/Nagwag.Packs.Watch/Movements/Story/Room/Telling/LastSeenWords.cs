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
        var seen = new WithHoles(Join(who), tellTime(at));
        return MessageText.Format(PlainMessage.LastSaw, seen);
    }

    /// <summary>Everybody one by one, or only how many they are. Two who look the same would read as one.</summary>
    public static string Join(IReadOnlyList<string> who)
    {
        if (who.Count <= MostNamed && who.Distinct().Count() == who.Count) return string.Join(" and ", who);

        var several = new WordsHoles($"{who.Count}");
        return MessageText.Format(PlainMessage.People, several);
    }

    /// <summary>"The woman in the blue dress", or "a woman" when their clothes aren't known.</summary>
    public static string Describe(RoomMember one)
    {
        if (TellClothes(one) is { Length: > 0 } dressed)
        {
            var whole = new WithHoles(one.Name.What, dressed);
            return MessageText.Format(PlainMessage.TheDressed, whole);
        }

        var what = new WordsHoles(one.Name.What);
        return MessageText.Format(PlainMessage.A, what);
    }

    /// <summary>"In the blue dress"; empty when that isn't known.</summary>
    public static string TellClothes(RoomMember one)
    {
        var worn = one.Last.Looks?.TellClothing() ?? "";
        // "In black" says so by itself already.
        if (worn.Length == 0 || worn.StartsWith("in ", StringComparison.Ordinal)) return worn;

        var clothes = new WordsHoles(worn);
        return MessageText.Format(PlainMessage.InThe, clothes);
    }
}
