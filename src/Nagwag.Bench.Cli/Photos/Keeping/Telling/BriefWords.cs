using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Keeping.Events;
using Nagwag.Bench.Cli.Messages.Keeping.Events.Holes;
using Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Coming;

namespace Nagwag.Bench.Cli.Photos.Keeping.Telling;

/// <summary>
/// Several events in a few words, in the order they happened. The newest is always among them, and when not all fit it
/// says how many came before.
/// </summary>
internal static class BriefWords
{
    /// <summary>The words stay under this, unless one event alone needs more.</summary>
    private const int MostWords = 50;

    /// <summary>How many people and things are named of one event.</summary>
    private const int MostNamed = 3;

    /// <summary>The events in one text; none when there are none.</summary>
    /// <param name="events">A sentence for each event, the newest first.</param>
    /// <param name="unreadable">How many more there are that couldn't be read.</param>
    public static string? Tell(IReadOnlyList<string> events, int unreadable)
    {
        if (events.Count == 0) return null;

        return Enumerable.Range(0, events.Count).Select(left => TellNewest(events.Count - left))
            .FirstOrDefault(text => text.Split(' ').Length < MostWords) ?? TellNewest(1);

        string TellNewest(int count)
        {
            var told = string.Join(' ', events.Take(count).Reverse());
            var newest = new NewestHoles(told, events.Count - count);
            if (count < events.Count) told = MessageText.Format(EventWordsText.Newest, newest);
            var damaged = new HowManyMoreHoles(unreadable);
            return unreadable == 0 ? told : $"{told} {MessageText.Format(EventWordsText.MoreUnreadable, damaged)}";
        }
    }

    /// <summary>One event in a sentence.</summary>
    /// <param name="began">When it began, in the person's own time.</param>
    /// <param name="now">The time now, likewise.</param>
    /// <param name="names">Who and what came, each once.</param>
    /// <param name="people">The most people on one photo; none when that isn't known.</param>
    public static string TellOne(DateTime began, DateTime now, IReadOnlyList<string> names, int? people)
    {
        var at = began.ToString(began.Date == now.Date ? "HH:mm" : "d MMMM HH:mm", CultureInfo.InvariantCulture);
        var came = new CameAtHoles(at, names.Count > 0 ? Join(names) : MessageText.Format(people switch
        {
            0 => EventWordsText.CameNobody,
            null => EventWordsText.CameUnknown,
            _ => EventWordsText.CameSomebody
        }));
        return MessageText.Format(EventWordsText.CameAt, came);
    }

    /// <summary>These words with "a" or "an" before them.</summary>
    public static string AddArticle(string what)
    {
        var words = new JustWordsHoles(what);
        return MessageText.Format("aeiou".Contains(what[0], StringComparison.Ordinal)
            ? EventWordsText.OneBeforeVowel
            : EventWordsText.OneOfThem, words);
    }

    private static string Join(IReadOnlyList<string> names)
    {
        List<string> told = [.. names.Take(MostNamed)];
        var more = new HowManyMoreHoles(names.Count - MostNamed);
        if (more.Count > 0) told.Add(MessageText.Format(EventWordsText.CameMore, more));
        return told.Count == 1 ? told[0] : $"{string.Join(", ", told[..^1])} and {told[^1]}";
    }
}
