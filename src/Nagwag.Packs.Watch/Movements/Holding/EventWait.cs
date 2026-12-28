namespace Nagwag.Packs.Watch.Movements.Holding;

/// <summary>
/// Waits a short while for the Eye to open its event for a movement, since the Eye notices by rules of its own and may
/// come a little after the movement was heard here.
/// </summary>
/// <param name="hold">Looks at the Eye.</param>
/// <param name="limits">How often to look, and for how long.</param>
/// <param name="clock">The time, by its steady clock.</param>
internal sealed class EventWait(PhotoLock hold, EventPhotoLimits limits, TimeProvider clock)
{
    /// <summary>
    /// What still stands in the way of a photo that nobody asked for once the Eye had its time; none when nothing does.
    /// </summary>
    public async Task<PhotoHold?> FindHoldAsync(CancellationToken stop)
    {
        var since = clock.GetTimestamp();
        while (true)
        {
            var found = (await hold.LookAsync(stop)).Hold;
            // Time brings an event, and nothing else that was missing.
            if (found is not (PhotoHold.NoEvent or PhotoHold.UsedEvent)) return found;

            var left = limits.LookFor - clock.GetElapsedTime(since);
            if (left <= TimeSpan.Zero) return found;
            await Task.Delay(left < limits.LookEvery ? left : limits.LookEvery, clock, stop);
        }
    }
}
