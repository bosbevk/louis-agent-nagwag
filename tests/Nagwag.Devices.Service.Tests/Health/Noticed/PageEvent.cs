using System.Text.Json;

namespace Nagwag.Devices.Service.Tests.Health.Noticed;

/// <summary>
/// The newest event as the health page's own text tells it, the sensors joined with a comma. Every value is as it was
/// written, so a test sees the wire and not what a reader makes of it.
/// </summary>
internal sealed record PageEvent(string? EventId, string? NoticedAtUtc, string NoticedBy, bool IsDriving)
{
    /// <summary>What this health page tells of the newest event, or nothing when it says there was none.</summary>
    public static PageEvent? ReadFrom(JsonElement page)
    {
        var newest = page.GetProperty("newestEvent");
        if (newest.ValueKind == JsonValueKind.Null)
            return null;

        var sensors = newest.GetProperty("noticedBy").EnumerateArray().Select(sensor => sensor.GetString());
        return new PageEvent(newest.GetProperty("eventId").GetString(), newest.GetProperty("noticedAtUtc").GetString(),
            string.Join(", ", sensors), newest.GetProperty("isDriving").GetBoolean());
    }
}
