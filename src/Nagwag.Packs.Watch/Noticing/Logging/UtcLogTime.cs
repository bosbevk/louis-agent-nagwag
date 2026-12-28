using System.Globalization;

namespace Nagwag.Packs.Watch.Noticing.Logging;

/// <summary>
/// How a time stands in the log: ISO 8601 in UTC to the thousandth, so a line can be laid beside the Eye's own log.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0046-dates-are-utc.md">the framework's ADR 0046: dates are UTC</seealso>
internal static class UtcLogTime
{
    private const string Iso8601Utc = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    /// <summary>This time as every line writes it.</summary>
    public static string Write(DateTimeOffset at) => at.UtcDateTime.ToString(Iso8601Utc, CultureInfo.InvariantCulture);
}
