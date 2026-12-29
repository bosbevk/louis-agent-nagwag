using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Packs.Watch.Movements.Holding;

/// <summary>
/// Looks at the Eye right before each ask for a photo that nobody asked for. Only the Eye the chat opened with may take
/// one. How often its camera may take one while it is warm, the Eye itself decides, for everybody who asks.
/// </summary>
/// <param name="opening">The read of the Eye's health the chat opened with.</param>
/// <param name="readHealth">Reads the Eye's health now.</param>
/// <param name="opensByItself">
/// Whether the photo opens on the person's screen by itself. Such a one needs an event of the Eye that had none yet and
/// a pretend camera, where the AI that is woken has its own limits and looks through any.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class PhotoLock(HealthRead opening, Func<Task<HealthRead>> readHealth, bool opensByItself = true)
{
    /// <summary>
    /// The last event the camera was asked for, or the one that was there when the chat opened. The Eye shows its
    /// newest alone, and an id never comes back, so one is enough to remember.
    /// </summary>
    private DeviceEventId? _used = opening.Health?.NewestEvent?.EventId;

    /// <summary>The Eye's newest event that any read of it found, whether or not a photo was asked for.</summary>
    private DeviceEventId? _seen = opening.Health?.NewestEvent?.EventId;

    /// <summary>Whether a photo may ever be asked for, which takes an Eye whose health was read at the start.</summary>
    public bool CanEverAsk => opening.Health is not null;

    /// <summary>What the Eye says now. It gives up when it is told to.</summary>
    public async Task<Look> LookAsync(CancellationToken ending)
    {
        // Two unread healths tell nothing of whether it is one Eye, so nothing is asked of whatever answers now.
        if (opening.Health is null) return new Look(PhotoHold.OpeningUnread, Newest: null);

        var now = await readHealth().WaitAsync(ending);
        _seen = now.Health?.NewestEvent?.EventId ?? _seen;
        return new Look(FindHold(now), now.Health?.NewestEvent?.EventId);
    }

    /// <summary>
    /// Whether the Eye opened an event since it was last looked at, and that event; without a read of this same Eye
    /// nobody knows.
    /// </summary>
    public async Task<(bool IsKnown, NoticedEvent? New)> FindNewEventAsync(CancellationToken ending)
    {
        var now = await readHealth().WaitAsync(ending);
        if (now.Health is not { } health || !now.IsSameEyeAs(opening)) return (false, null);
        if (health.NewestEvent is not { } newest || newest.EventId == _seen) return (true, null);

        _seen = newest.EventId;
        return (true, newest);
    }

    /// <summary>The camera is asked for this event, so no other photo is. None leaves the last one as it is.</summary>
    public void Use(DeviceEventId? asked) => _used = asked ?? _used;

    /// <summary>Why the camera may not be asked, by this read of the Eye's health, or none when it may.</summary>
    private PhotoHold? FindHold(HealthRead now)
    {
        if (now.Health is not { } health) return PhotoHold.HealthUnread;
        if (!now.IsSameEyeAs(opening)) return PhotoHold.AnotherEye;
        if (!opensByItself) return null;
        if (!health.PretendParts.Contains(DevicePart.CameraModule)) return PhotoHold.RealCamera;
        if (health.NewestEvent is not { } newest) return PhotoHold.NoEvent;

        return newest.EventId == _used ? PhotoHold.UsedEvent : null;
    }

    /// <summary>One look at the Eye.</summary>
    /// <param name="Hold">Why its camera may not be asked, or none when it may.</param>
    /// <param name="Newest">The newest event it opened; none when it has opened none, or didn't say.</param>
    internal sealed record Look(PhotoHold? Hold, DeviceEventId? Newest);
}
