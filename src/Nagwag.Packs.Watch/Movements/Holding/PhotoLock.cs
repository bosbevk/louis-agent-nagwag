using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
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
/// <param name="clock">The time it waits by; left out, the computer's own.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class PhotoLock(HealthRead opening, Func<Task<HealthRead>> readHealth, bool opensByItself = true,
    TimeProvider? clock = null)
{
    /// <summary>How long an ask waits at most for an Eye that is about to wake.</summary>
    private static readonly TimeSpan WakesWithin = TimeSpan.FromSeconds(0.5);

    /// <summary>
    /// How old the movement may be for that. An Eye reads its sensors every half second, so one that still watches
    /// after this isn't about to wake, and a photo that waited long for the camera has no time to lose.
    /// </summary>
    private static readonly TimeSpan MayWakeFor = TimeSpan.FromSeconds(1);

    /// <summary>The pause before each next look at such an Eye.</summary>
    private static readonly TimeSpan LooksAgainAfter = TimeSpan.FromSeconds(0.1);

    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    /// <summary>
    /// The last event the camera was asked for, or the one that was there when the chat opened. The Eye shows its
    /// newest alone, and an id never comes back, so one is enough to remember.
    /// </summary>
    private DeviceEventId? _used = opening.Health?.NewestEvent?.EventId;

    /// <summary>
    /// Called each time the camera is at work on an ask that was let through. It must be quick and never throw.
    /// </summary>
    public Action? WhenUnderWay { get; set; }

    /// <summary>What the Eye says now. It gives up when it is told to.</summary>
    public async Task<Look> LookAsync(CancellationToken ending, bool pretendOnly = false)
    {
        // Two unread healths tell nothing of whether it is one Eye, so nothing is asked of whatever answers now.
        if (opening.Health is null) return new Look(PhotoHold.OpeningUnread, Newest: null);

        var now = await readHealth().WaitAsync(ending);
        return new Look(FindHold(now, pretendOnly), now.Health?.NewestEvent?.EventId,
            now.Health?.State is OperatingState.Watching);
    }

    /// <summary>
    /// What the Eye says once a sensor woke it, or after half a second when it still only watches. An Eye drops the
    /// photo it takes as it wakes, so an ask made just before that comes to nothing.
    /// </summary>
    /// <param name="movedAt">When the sensor noticed it. An Eye that had time to wake since isn't waited for.</param>
    /// <param name="ending">Gives it up.</param>
    /// <param name="pretendOnly">Whether the camera has to be a pretend one.</param>
    public async Task<Look> LookOnceAwakeAsync(DateTimeOffset movedAt, CancellationToken ending,
        bool pretendOnly = false)
    {
        var look = await LookAsync(ending, pretendOnly);
        if (_clock.GetUtcNow() - movedAt > MayWakeFor) return look;

        using var time = new CancellationTokenSource(WakesWithin, _clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(ending, time.Token);
        try
        {
            while (look is { Hold: null, IsWatching: true })
            {
                await Task.Delay(LooksAgainAfter, _clock, either.Token);
                var next = await LookAsync(either.Token, pretendOnly);
                // The look before it let the photo through, so one that fails here doesn't cost it.
                if (next.Hold is PhotoHold.HealthUnread) return look;

                look = next;
            }
        }
        catch (OperationCanceledException) when (!ending.IsCancellationRequested)
        {
            // It didn't wake in that time, and is asked as it is.
        }

        return look;
    }

    /// <summary>The camera is asked for this event, so no other photo is. None leaves the last one as it is.</summary>
    public void Use(DeviceEventId? asked) => _used = asked ?? _used;

    /// <summary>Why the camera may not be asked, by this read of the Eye's health, or none when it may.</summary>
    private PhotoHold? FindHold(HealthRead now, bool pretendOnly)
    {
        if (now.Health is not { } health) return PhotoHold.HealthUnread;
        if (!now.IsSameEyeAs(opening)) return PhotoHold.AnotherEye;
        if ((opensByItself || pretendOnly) && !health.PretendParts.Contains(DevicePart.CameraModule))
            return PhotoHold.RealCamera;
        if (!opensByItself) return null;
        if (health.NewestEvent is not { } newest) return PhotoHold.NoEvent;

        return newest.EventId == _used ? PhotoHold.UsedEvent : null;
    }

    /// <summary>One look at the Eye.</summary>
    /// <param name="Hold">Why its camera may not be asked, or none when it may.</param>
    /// <param name="Newest">The newest event it opened; none when it has opened none, or didn't say.</param>
    /// <param name="IsWatching">Whether it only watches, so no movement has woken it yet.</param>
    internal sealed record Look(PhotoHold? Hold, DeviceEventId? Newest, bool IsWatching = false);
}
