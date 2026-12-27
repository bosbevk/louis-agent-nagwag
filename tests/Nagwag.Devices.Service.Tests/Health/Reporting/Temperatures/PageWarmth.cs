using System.Text.Json;

namespace Nagwag.Devices.Service.Tests.Health.Reporting.Temperatures;

/// <summary>
/// What a health page tells of the Pi's chip: when the Eye answered, the number and when it was read, or why there is
/// none.
/// </summary>
internal sealed record PageWarmth(string? AnsweredAt, bool Measured, double? Celsius, string? ReadAt, string? Missing)
{
    /// <summary>
    /// The page's word on the Pi's chip, or nothing when it has none. Whatever the page has no number, time or reason
    /// for must stand there as null, never be left out.
    /// </summary>
    public static PageWarmth? ReadFrom(JsonElement page)
    {
        if (!page.TryGetProperty("warmth", out var warmth) || warmth.ValueKind != JsonValueKind.Object)
            return null;

        var chip = warmth.GetProperty("temperatures").EnumerateArray()
            .Where(one => one.GetProperty("of").GetString() == "pi_chip").ToList();
        if (chip is not [var pi])
            return null;

        var number = pi.GetProperty("celsius");
        var value = number.GetProperty("value");
        return new PageWarmth(warmth.GetProperty("answeredAtUtc").GetString(),
            number.GetProperty("measured").GetBoolean(),
            value.ValueKind == JsonValueKind.Null ? null : value.GetDouble(),
            pi.GetProperty("readAtUtc").GetString(), pi.GetProperty("missing").GetString());
    }

    /// <summary>How old the number was as the Eye answered, by the page's own two times.</summary>
    public TimeSpan? Age() => ReadAt is null || AnsweredAt is null
        ? null
        : DateTimeOffset.Parse(AnsweredAt) - DateTimeOffset.Parse(ReadAt);
}
