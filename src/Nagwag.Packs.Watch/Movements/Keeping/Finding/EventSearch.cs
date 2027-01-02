using Nagwag.Packs.Watch.Movements.Keeping.Finding.Asking;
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

    /// <summary>The longest that still says which photo is meant, whatever the words.</summary>
    private static readonly TimeSpan ShortTime = TimeSpan.FromHours(1);

    /// <summary>The one time of day that was asked for, with no later end; none for a stretch or a day.</summary>
    public TimeOnly? Moment { get; init; }

    /// <summary>Whether it is a short time with both its ends, so what was taken then is most likely meant.</summary>
    public bool IsShort => From is { } from && To is { } to && to - from <= ShortTime;

    /// <summary>Whether that was all there was to look for.</summary>
    public bool IsOnlyOfOrigin => LeftOutOrigin && Words.Count == 0;

    /// <summary>
    /// Reads the day, the times and the words as a person or a model says them, each left out when it is blank. False
    /// when a day or a time is anything else. An entry with somebody's skin or origin in it is left out whole.
    /// </summary>
    /// <param name="when">The day, and the times it starts from and ends with.</param>
    /// <param name="words">What was read or told.</param>
    /// <param name="people">Whether somebody has to be in them.</param>
    /// <param name="now">The time now, as the person's clock has it.</param>
    /// <param name="search">What is looked for then.</param>
    public static bool TryParse((string Day, string From, string To) when, IReadOnlyList<string> words,
        PeopleWanted people, DateTime now, out EventSearch search)
    {
        var asked = AskedTime.Read(when.Day, when.From, when.To, now);
        // Without them "black man" would be any man, and with them it finds a man in black clothes.
        List<string> given = [.. words.Where(word => SplitWords(word).Count > 0)];
        var looked = AskedWords.Read(given.Where(word => !SaysOrigin(word)).Select(SplitWords));
        search = new EventSearch(asked?.Day, asked?.From, asked?.To, looked, people)
        {
            LeftOutOrigin = given.Exists(SaysOrigin),
            Moment = asked?.Moment
        };
        return asked is not null;
    }

    /// <summary>The same, and where one time of day was asked for alone, only the minute it is in.</summary>
    public EventSearch InItsMinute()
    {
        if (Moment is not { } at) return this;

        var minute = new TimeOnly(at.Hour, at.Minute);
        return this with { From = minute, To = minute };
    }

    /// <summary>The same time with looser words, the nearest first; none when there is none.</summary>
    public IEnumerable<EventSearch> Loosen() => AskedWords.Loosen(Words).Select(words => this with { Words = words });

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

    /// <summary>
    /// Whether one of the words looked for is in this text: each whole word of it, in any order, and a garment by any
    /// of its everyday names. More than one car is a car too.
    /// </summary>
    public bool Fits(string text)
    {
        var there = SplitWords(text);
        return Words.Any(phrase => AreAmong(SplitWords(phrase), there));
    }

    /// <summary>
    /// The garments in these texts that fit though they were asked for by another name, such as the dress for a top.
    /// </summary>
    public IReadOnlyList<string> ListByOtherNames(IEnumerable<string> texts) =>
    [
        .. GarmentWords.ListByOtherNames([.. Words.SelectMany(SplitWords)], texts.SelectMany(SplitWords))
            .Distinct(StringComparer.OrdinalIgnoreCase)
    ];

    /// <summary>The same of one person, who was called each of these kinds on some photo of their visit.</summary>
    /// <param name="text">What was read of them on one photo.</param>
    /// <param name="kinds">A man, a woman, a child or a person, each that they were ever called.</param>
    public bool FitsSomebody(string text, IReadOnlyCollection<string> kinds) => Words.Any(Fits(text, kinds));

    /// <summary>Whether they fit by an entry that says only who they are and what they wear.</summary>
    /// <param name="text">What was read of them on one photo.</param>
    /// <param name="kinds">Likewise.</param>
    public bool FitsLooks(string text, IReadOnlyCollection<string> kinds) =>
        Words.Where(AskedWords.SaysLooksAlone).Any(Fits(text, kinds));

    private static Func<string, bool> Fits(string text, IReadOnlyCollection<string> kinds)
    {
        string[] there = [.. SplitWords(text), .. kinds];
        return phrase => AreAmong(AskedWords.LeaveOutUnknownKind(SplitWords(phrase), kinds), there);
    }

    /// <summary>Whether each word asked for is among these, whatever name it goes by there.</summary>
    private static bool AreAmong(IReadOnlyList<string> asked, IReadOnlyList<string> there)
    {
        var names = PutAlike(there).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return PutAlike(GarmentWords.JoinTShirt(asked).Where(word => !GarmentWords.IsAmong(word, there)))
            .All(names.Contains);
    }

    /// <summary>These words with one name for each garment, vehicle and animal, whatever it was called.</summary>
    private static IEnumerable<string> PutAlike(IEnumerable<string> words) =>
        GarmentWords.PutAlike(words).Select(ThingWords.NameOf);

    private static bool SaysOrigin(string entry)
    {
        var words = SplitWords(entry);
        return OriginWords.TakeOut(words).Count < words.Count;
    }

    /// <summary>The words of a text, without what stands between them.</summary>
    private static List<string> SplitWords(string text)
    {
        var letters = text.Select(letter => char.IsLetterOrDigit(letter) ? letter : ' ').ToArray();
        return [.. new string(letters).Split(' ', StringSplitOptions.RemoveEmptyEntries)];
    }
}
