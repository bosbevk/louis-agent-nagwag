using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Packs.Watch.Movements.Holding;

/// <summary>
/// Looks at the Eye right before each ask for a photo that nobody asked for. Only the Eye the chat opened with may take
/// one, only while it says itself that its camera is a pretend one or a supervised try runs, and only one for each
/// event it opens, unless whoever asks has limits of its own.
/// </summary>
/// <param name="opening">The read of the Eye's health the chat opened with.</param>
/// <param name="readHealth">Reads the Eye's health now.</param>
/// <param name="onePerEvent">Whether each photo needs an event of the Eye that had none yet.</param>
/// <param name="supervised">The try in which a real camera may be asked too, while it runs; none, and never.</param>
internal sealed class PhotoLock(HealthRead opening, Func<Task<HealthRead>> readHealth, bool onePerEvent = true,
    SupervisedTry? supervised = null)
{
    /// <summary>
    /// The last event the camera was asked for, or the one that was there when the chat opened. The Eye shows its
    /// newest alone, and an id never comes back, so one is enough to remember.
    /// </summary>
    private DeviceEventId? _used = opening.Health?.NewestEvent?.EventId;

    /// <summary>What the Eye says now. It gives up when it is told to.</summary>
    public async Task<Look> LookAsync(CancellationToken ending)
    {
        // Two unread healths tell nothing of whether it is one Eye, so nothing is asked of whatever answers now.
        if (opening.Health is null) return new Look(PhotoHold.OpeningUnread, Newest: null);

        var now = await readHealth().WaitAsync(ending);
        return new Look(FindHold(now), now.Health?.NewestEvent?.EventId);
    }

    /// <summary>The camera is asked for this event, so no other photo is. None leaves the last one as it is.</summary>
    public void Use(DeviceEventId? asked) => _used = asked ?? _used;

    /// <summary>Why the camera may not be asked, by this read of the Eye's health, or none when it may.</summary>
    private PhotoHold? FindHold(HealthRead now)
    {
        if (now.Health is not { } health) return PhotoHold.HealthUnread;
        if (!now.IsSameEyeAs(opening)) return PhotoHold.AnotherEye;
        if (!health.PretendParts.Contains(DevicePart.CameraModule) && supervised is not { IsRunning: true })
            return PhotoHold.RealCamera;
        if (!onePerEvent) return null;
        if (health.NewestEvent is not { } newest) return PhotoHold.NoEvent;

        return newest.EventId == _used ? PhotoHold.UsedEvent : null;
    }

    /// <summary>One look at the Eye.</summary>
    /// <param name="Hold">Why its camera may not be asked, or none when it may.</param>
    /// <param name="Newest">The newest event it opened; none when it has opened none, or didn't say.</param>
    internal sealed record Look(PhotoHold? Hold, DeviceEventId? Newest);
}
