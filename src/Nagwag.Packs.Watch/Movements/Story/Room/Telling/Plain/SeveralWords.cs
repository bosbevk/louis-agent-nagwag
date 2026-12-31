using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Plain;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using static Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain.SightingWords;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;

/// <summary>How several people of one photo are told of together.</summary>
internal static class SeveralWords
{
    /// <summary>So many, in a word where there is one.</summary>
    public static string Count(int people) => people switch
    {
        2 => Text(PlainMessage.Two),
        3 => Text(PlainMessage.Three),
        4 => Text(PlainMessage.Four),
        5 => Text(PlainMessage.Five),
        _ => people.ToString(CultureInfo.InvariantCulture)
    };

    /// <summary>
    /// What all of them do, with their place only when that is the same; none when they do different things or nothing
    /// is known.
    /// </summary>
    public static string? TellAlike(IReadOnlyList<Sighting> seen)
    {
        var told = seen.Select(Tell).Distinct().ToList();
        var doing = seen.Select(one => Tell(one with { Spot = StorySpot.CannotTell })).Distinct().ToList();
        if (doing.Count > 1 || doing[0] == Text(PlainMessage.There)) return null;

        return told.Count == 1 ? told[0] : doing[0];
    }

    /// <summary>What each of them does, as "One is crossing the road, and one is standing on the left."</summary>
    public static string TellEach(IReadOnlyList<Sighting> seen)
    {
        List<string> each = [.. seen.Select(one => Fill(PlainMessage.One, Tell(one)))];
        var before = string.Join(", ", each.SkipLast(1));
        return EndWhole(before.Length == 0 ? each[^1] : Fill(PlainMessage.AndLast, before, each[^1]));
    }

    /// <summary>
    /// That there may be more than are sure, and what each of them does, such as "I see 1 person, maybe 2. One is …".
    /// </summary>
    /// <param name="sure">Those who are sure.</param>
    /// <param name="others">The others whom only a model described.</param>
    /// <param name="most">The most that anybody counted.</param>
    public static string TellMaybeMore(IReadOnlyList<Sighting> sure, IReadOnlyList<Sighting> others, int most)
    {
        var holes = new MaybeMoreHoles(CountWords.Tell(sure.Count), most);
        return $"{MessageText.Format(PlainMessage.MaybeMore, holes)} {TellEach([.. sure, .. others])}";
    }

    /// <summary>These words as a sentence, with a capital and a full stop.</summary>
    public static string EndWhole(string words) => Begin(words.EndsWith('.') ? words : $"{words}.");

    /// <summary>The same with a capital.</summary>
    public static string Begin(string words) =>
        words.Length == 0 ? "" : $"{char.ToUpperInvariant(words[0])}{words[1..]}";
}
