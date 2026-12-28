using System.Globalization;
using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Photos.Showing;

/// <summary>The person's own time in an Eye's words, so the AI is given it ready made and works nothing out.</summary>
internal static partial class LocalTimes
{
    /// <summary>
    /// These words with each time in UTC written as the person's own, to the minute, and with its date when that isn't
    /// today.
    /// </summary>
    public static string Ready(string said, TimeProvider clock) => Stamp().Replace(said, found =>
    {
        if (!DateTimeOffset.TryParse(found.Value, CultureInfo.InvariantCulture, out var when)) return found.Value;

        var local = TimeZoneInfo.ConvertTime(when, clock.LocalTimeZone);
        var today = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), clock.LocalTimeZone).Date;
        var pattern = local.Date == today ? "HH:mm" : "d MMMM HH:mm";
        return local.ToString(pattern, CultureInfo.InvariantCulture);
    });

    /// <summary>A time as an Eye writes one, ISO 8601 ending in Z.</summary>
    [GeneratedRegex(@"\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d+)?Z")]
    private static partial Regex Stamp();
}
