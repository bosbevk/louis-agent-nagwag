using System.Globalization;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Asking;

/// <summary>
/// The day and the times of day somebody asked about, read from what a model wrote of them: "today" and "last night"
/// as a person says them, or a date and a time in one of the ways they are written.
/// </summary>
/// <param name="Day">The day; none for any.</param>
/// <param name="From">The time of day it starts from; none for the start of the day.</param>
/// <param name="To">The minute it ends with; none for the day's end.</param>
internal sealed record AskedTime(DateOnly? Day, TimeOnly? From, TimeOnly? To)
{
    /// <summary>The one time of day that was said, with no later end; none for a stretch or a whole day.</summary>
    public TimeOnly? Moment { get; init; }

    private static readonly string[] Dates =
        ["yyyy-MM-dd", "yyyy/MM/dd", "d MMMM yyyy", "MMMM d, yyyy", "MMMM d yyyy", "d MMM yyyy"];

    private static readonly string[] DatesWithoutYear = ["d MMMM", "MMMM d", "d MMM"];

    private static readonly string[] Times = ["H:mm", "H:mm:ss", "htt", "h tt", "h:mmtt", "h:mm tt"];

    /// <summary>When an evening begins and when its night is over.</summary>
    private static readonly (TimeOnly Begins, TimeOnly IsOver) Night = (new TimeOnly(18, 0), new TimeOnly(6, 0));

    /// <summary>What these say; none when one of them is no day or no time.</summary>
    /// <param name="day">The day, or blank.</param>
    /// <param name="from">The time of day it starts from, or blank.</param>
    /// <param name="to">The time of day it ends with, or blank.</param>
    /// <param name="now">The time now, as the person's clock has it.</param>
    public static AskedTime? Read(string day, string from, string to, DateTime now)
    {
        var (starts, ends) = (ReadTime(from), ReadTime(to));
        // A day may stand where a time goes.
        if (!IsGiven(day) && IsGiven(from) && starts is null) return Read(from, "", to, now);
        if (!IsGiven(day) && IsGiven(to) && ends is null) return Read(to, from, "", now);
        if ((IsGiven(from) && starts is null) || (IsGiven(to) && ends is null)) return null;
        // A day that ends at midnight is the whole of it.
        if (ends == TimeOnly.MinValue && starts is null or { Ticks: 0 }) ends = null;
        // Midnight alone is where a day begins, which a model writes for the whole of it.
        var moment = (!IsGiven(to) || ends == starts) && starts is { Ticks: > 0 } ? starts : null;
        if (!IsGiven(day)) return new AskedTime(null, starts, ends) { Moment = moment };

        var today = DateOnly.FromDateTime(now);
        // After midnight the night that goes on began yesterday.
        var evening = TimeOnly.FromDateTime(now) < Night.IsOver ? today.AddDays(-1) : today;
        var said = string.Join(' ', day.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var asked = said switch
        {
            "last night" or "yesterday night" or "yesterday evening" => OfNight(today.AddDays(-1)),
            "tonight" or "this evening" => OfNight(evening),
            "today" or "now" or "this morning" or "this afternoon" => new AskedTime(today, starts, ends),
            // Every event says its day.
            "this week" or "any" or "any day" or "all" => new AskedTime(null, starts, ends),
            "yesterday" => new AskedTime(today.AddDays(-1), starts, ends),
            var other => (ReadWeekday(other, today) ?? ReadDate(other, today)) is { } on
                ? new AskedTime(on, starts, ends)
                : null
        };
        return asked is null ? null : asked with { Moment = moment };

        AskedTime OfNight(DateOnly on) => new(on, starts ?? Night.Begins, ends ?? Night.IsOver);
    }

    /// <summary>The newest day of this name, and with "last" one before today.</summary>
    private static DateOnly? ReadWeekday(string day, DateOnly today)
    {
        var name = day.Split(' ')[^1];
        return Enumerable.Range(day.StartsWith("last ", StringComparison.Ordinal) ? 1 : 0, 7)
            .Select(back => today.AddDays(-back))
            .Where(on => on.DayOfWeek.ToString().Equals(name, StringComparison.OrdinalIgnoreCase))
            .Select(on => (DateOnly?)on).FirstOrDefault();
    }

    /// <summary>A date, with a time behind it or not. One without its year is the last there was.</summary>
    private static DateOnly? ReadDate(string day, DateOnly today)
    {
        if (TryRead(day, Dates) is { } whole) return whole;
        if (TryRead(day.Split(' ', 't')[0], Dates) is { } before && ReadTime(day) is not null) return before;
        if (TryRead($"{day} {today.Year}", Dates) is not { } on || TryRead(day, DatesWithoutYear) is null) return null;

        return on > today ? on.AddYears(-1) : on;

        static DateOnly? TryRead(string text, string[] ways) => DateOnly.TryParseExact(text, ways,
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
    }

    /// <summary>A time of day, also one behind a date.</summary>
    private static TimeOnly? ReadTime(string text)
    {
        var time = text.Trim();
        // The day's end, which a clock has no time for.
        if (time == "24:00") return TimeOnly.MinValue;
        if (time.Length > 10 && time[4] == '-' && time[10] is 'T' or 't' or ' ') time = time[11..].TrimEnd('Z', 'z');
        return TimeOnly.TryParseExact(time, Times, CultureInfo.InvariantCulture, DateTimeStyles.None, out var read)
            ? read
            : null;
    }

    private static bool IsGiven(string text) => !string.IsNullOrWhiteSpace(text);
}
