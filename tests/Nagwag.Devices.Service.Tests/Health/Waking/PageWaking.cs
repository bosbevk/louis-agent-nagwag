using System.Text.Json;

namespace Nagwag.Devices.Service.Tests.Health.Waking;

/// <summary>
/// The newest event as the health page's own text tells it, the sensors joined with a comma. Every value is as it was
/// written, so a test sees the wire and not what a reader makes of it.
/// </summary>
internal sealed record PageWaking(string? EventId, string? NoticedAtUtc, string NoticedBy, bool IsDriving)
{
    /// <summary>What this health page tells of the newest event, or nothing when it says there was none.</summary>
    public static PageWaking? ReadFrom(JsonElement page)
    {
        var waking = page.GetProperty("lastWaking");
        if (waking.ValueKind == JsonValueKind.Null)
            return null;

        var sensors = waking.GetProperty("noticedBy").EnumerateArray().Select(sensor => sensor.GetString());
        return new PageWaking(waking.GetProperty("eventId").GetString(), waking.GetProperty("noticedAtUtc").GetString(),
            string.Join(", ", sensors), waking.GetProperty("isDriving").GetBoolean());
    }
}
