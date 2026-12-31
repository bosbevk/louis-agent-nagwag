using System.Globalization;

namespace Nagwag.Bench.Cli.Photos.Keeping;

/// <summary>
/// What an event's folder is called: its day, and in that its time, both as the person's clock had them. A second
/// folder for the same moment has a number behind it.
/// </summary>
/// <param name="Began">When it began, in the person's own time, to the second.</param>
/// <param name="Number">Which folder of that moment it is, from 1.</param>
internal sealed record EventName(DateTime Began, int Number)
{
    private const string DayFormat = "yyyy-MM-dd";
    private const string TimeFormat = "HH-mm-ss";

    /// <summary>Its path under the folder that holds all events.</summary>
    public string Path => System.IO.Path.Combine(Write(DayFormat),
        Number == 1 ? Write(TimeFormat) : string.Create(CultureInfo.InvariantCulture, $"{Write(TimeFormat)}-{Number}"));

    /// <summary>What it is called in the chat, such as 2026-12-31 19-26-44.</summary>
    public string Tell() => Path.Replace(System.IO.Path.DirectorySeparatorChar, ' ');

    /// <summary>The first name for an event that began then.</summary>
    public static EventName Of(DateTimeOffset at, TimeProvider clock) =>
        new(TimeZoneInfo.ConvertTime(at, clock.LocalTimeZone).DateTime, 1);

    /// <summary>Whether a folder is named as a day's is.</summary>
    public static bool IsDay(string name) =>
        DateTime.TryParseExact(name, DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    /// <summary>Reads a day's folder and one in it, and gives none unless both are named exactly as ours are.</summary>
    public static EventName? Parse(string day, string time)
    {
        var bare = time.Length > TimeFormat.Length ? time[..TimeFormat.Length] : time;
        var number = 1;
        if (bare != time && !int.TryParse(time[(TimeFormat.Length + 1)..], NumberStyles.None,
                CultureInfo.InvariantCulture, out number)) return null;
        if (!DateTime.TryParseExact($"{day} {bare}", $"{DayFormat} {TimeFormat}", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var began)) return null;

        var name = new EventName(began, number);
        // Written again it has to be the same, so nothing that only looks like one of ours is taken for one.
        return name.Path == System.IO.Path.Combine(day, time) ? name : null;
    }

    private string Write(string format) => Began.ToString(format, CultureInfo.InvariantCulture);
}
