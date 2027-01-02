using System.Globalization;
using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Photos.Showing;

/// <summary>
/// A time as the person has it, the one rule for that. An Eye's words get it here too, so the AI is given it ready made
/// and works nothing out.
/// </summary>
public static partial class LocalTimes
{
    /// <summary>This time in the person's own zone, with its date before it when that isn't today.</summary>
    /// <param name="when">The time, in any zone.</param>
    /// <param name="clock">The time now, and the person's zone.</param>
    /// <param name="time">How the time of day is written, to the minute unless this says otherwise.</param>
    public static string Write(DateTimeOffset when, TimeProvider clock, string time = "HH:mm") =>
        Write(when, TimeZoneInfo.ConvertTime(clock.GetUtcNow(), clock.LocalTimeZone), clock.LocalTimeZone, time);

    /// <summary>The same, for whoever writes more than one time and has read the clock once for all of them.</summary>
    /// <param name="when">The time, in any zone.</param>
    /// <param name="now">The time now, in the person's zone.</param>
    /// <param name="zone">That zone.</param>
    /// <param name="time">How the time of day is written.</param>
    public static string Write(DateTimeOffset when, DateTimeOffset now, TimeZoneInfo zone, string time)
    {
        var local = TimeZoneInfo.ConvertTime(when, zone);
        var pattern = local.Date == now.Date ? time : $"d MMMM {time}";
        return local.ToString(pattern, CultureInfo.InvariantCulture);
    }

    /// <summary>This time in that zone with its day and whole date, to a tenth of a second.</summary>
    public static string WriteWhole(DateTimeOffset when, TimeZoneInfo zone) => TimeZoneInfo.ConvertTime(when, zone)
        .ToString("dddd d MMMM yyyy   HH:mm:ss.f", CultureInfo.InvariantCulture);

    /// <summary>
    /// These words with each time in UTC written as the person's own, to the minute, and with its date when that isn't
    /// today.
    /// </summary>
    public static string Ready(string said, TimeProvider clock) => Stamp().Replace(said, found =>
        DateTimeOffset.TryParse(found.Value, CultureInfo.InvariantCulture, out var when)
            ? Write(when, clock)
            : found.Value);

    /// <summary>A time as an Eye writes one, ISO 8601 ending in Z.</summary>
    [GeneratedRegex(@"\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d+)?Z")]
    private static partial Regex Stamp();
}
