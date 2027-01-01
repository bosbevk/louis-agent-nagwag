using System.Globalization;
using Nagwag.Packs.Watch.Outside;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding;

/// <summary>Which events are looked for. The times are the person's own.</summary>
/// <param name="Day">The day; none for every day that is kept.</param>
/// <param name="From">The time of day it starts from; none for the start of the day.</param>
/// <param name="To">The minute it ends with; none for the day's end. One before the start is the next day's.</param>
/// <param name="Words">What was read or told, any one of these; none for whatever it was.</param>
/// <param name="People">Whether somebody has to be in them.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record EventSearch(DateOnly? Day, TimeOnly? From, TimeOnly? To, IReadOnlyList<string> Words,
    PeopleWanted People)
{
    /// <summary>The most days one event is held against, however wrong its times are.</summary>
    private const int MostDays = 7;

    /// <summary>Whether an entry asked for somebody's skin or origin, by which nobody is looked for.</summary>
    public bool LeftOutOrigin { get; init; }

    /// <summary>Whether that was all there was to look for.</summary>
    public bool IsOnlyOfOrigin => LeftOutOrigin && Words.Count == 0;

    /// <summary>
    /// Reads a day as 2026-12-31 and times as 18:05, each left out when it is blank. False when one is anything else.
    /// An entry with somebody's skin or origin in it is left out whole.
    /// </summary>
    public static bool TryParse(string day, string from, string to, IReadOnlyList<string> words, PeopleWanted people,
        out EventSearch search)
    {
        DateOnly? onDay = DateOnly.TryParseExact(day.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date) ? date : null;
        var (starts, ends) = (ReadTime(from), ReadTime(to));
        // Without them "black man" would be any man, and with them it finds a man in black clothes.
        List<string> given = [.. words.Where(word => SplitWords(word).Count > 0)];
        search = new EventSearch(onDay, starts, ends, [.. given.Where(word => !SaysOrigin(word))], people)
        {
            LeftOutOrigin = given.Exists(SaysOrigin)
        };
        return IsGiven(day) == onDay is not null && IsGiven(from) == starts is not null &&
               IsGiven(to) == ends is not null;
    }

    /// <summary>Whether something that went on between these two moments falls in the time looked for.</summary>
    public bool Covers(DateTime start, DateTime end)
    {
        if (Day is null && From is null && To is null) return true;
        if (Day is { } day) return Meets(day);

        // The day before counts too, since a night that began then may go on into this one.
        var first = DateOnly.FromDateTime(start);
        return Enumerable.Range(first.DayNumber == 0 ? 0 : -1, MostDays).Select(first.AddDays).Any(Meets);

        bool Meets(DateOnly on)
        {
            var from = on.ToDateTime(From ?? TimeOnly.MinValue);
            var until = To is { } to ? on.ToDateTime(to).AddMinutes(1) : on.ToDateTime(TimeOnly.MinValue).AddDays(1);
            if (To < From) until = until.AddDays(1);
            return start < until && end >= from;
        }
    }

    /// <summary>Whether one of the words looked for is in this text: each whole word of it, in any order.</summary>
    public bool Fits(string text)
    {
        var there = SplitWords(text).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Words.Any(phrase => SplitWords(phrase).All(there.Contains));
    }

    private static bool SaysOrigin(string entry)
    {
        var words = SplitWords(entry);
        return OriginWords.TakeOut(words).Count < words.Count;
    }

    private static TimeOnly? ReadTime(string text) => TimeOnly.TryParseExact(text.Trim(), "HH:mm",
        CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ? time : null;

    private static bool IsGiven(string text) => !string.IsNullOrWhiteSpace(text);

    /// <summary>The words of a text, without what stands between them.</summary>
    private static List<string> SplitWords(string text)
    {
        var letters = text.Select(letter => char.IsLetterOrDigit(letter) ? letter : ' ').ToArray();
        return [.. new string(letters).Split(' ', StringSplitOptions.RemoveEmptyEntries)];
    }
}
