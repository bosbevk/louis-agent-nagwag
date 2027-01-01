using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.Plain;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling;

/// <summary>
/// Who one look showed, for a question about now right after it: "The one in the blue shirt was there at 11:49:49, in
/// the middle." It is made of the program's own fixed words.
/// </summary>
internal static class ShownWords
{
    /// <summary>The sentence; empty when the look showed nobody.</summary>
    /// <param name="members">Everybody and everything of the visit.</param>
    /// <param name="at">When its photo was taken.</param>
    /// <param name="tellTime">Writes a time as the person reads times.</param>
    public static string Tell(IReadOnlyList<RoomMember> members, DateTimeOffset at,
        Func<DateTimeOffset, string> tellTime)
    {
        List<RoomMember> shown = [.. members.Where(one => one.IsSomebodyHere && one.LastSeenAt == at)];
        if (shown.Count == 0) return "";

        // The place is only said of one, or nobody could tell whose it is.
        var spot = shown.Count == 1 ? StateWords.TellSpot(shown[0].Last.Spot) : "";
        var seen = new WithHoles(LastSeenWords.Join([.. shown.Select(Describe)]),
            spot.Length == 0 ? tellTime(at) : $"{tellTime(at)}, {spot}");
        var told = MessageText.Format(shown.Count == 1 ? PlainMessage.WasThere : PlainMessage.WereThere, seen);
        return $"{char.ToUpperInvariant(told[0])}{told[1..]}";
    }

    /// <summary>"The woman in the blue dress", and "the one in the blue shirt" of somebody of no known kind.</summary>
    private static string Describe(RoomMember one)
    {
        if (one.Name.What != PersonWord.Person.Wire()) return LastSeenWords.Describe(one);
        if (LastSeenWords.TellClothes(one) is not { Length: > 0 } dressed)
            return MessageText.Format(PlainMessage.Somebody);

        var clothes = new WordsHoles(dressed);
        return MessageText.Format(PlainMessage.TheOne, clothes);
    }
}
