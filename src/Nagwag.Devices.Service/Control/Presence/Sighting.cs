using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Service.Control.Presence;

/// <summary>
/// When one reading of the presence sensors was taken, which of them noticed something in it, the radar first, and the
/// number of its visit; the list is empty when neither did.
/// </summary>
public sealed record Sighting(DateTimeOffset NoticedAtUtc, IReadOnlyList<DevicePart> NoticedBy, long Visit)
{
    /// <summary>
    /// What the halves that count in this reading noticed, taken at this time, in the visit with this number. A sensor
    /// that was left out is never named, whatever it said.
    /// </summary>
    public static Sighting SightingOf(PresenceReply kept, DateTimeOffset takenAt, long visit)
    {
        List<DevicePart> noticedBy = [];
        if (kept.Radar is { Detected: true })
            noticedBy.Add(DevicePart.Radar);
        if (kept.Heat is { Detected: true })
            noticedBy.Add(DevicePart.HeatSensor);

        return new Sighting(takenAt, noticedBy, visit);
    }
}
