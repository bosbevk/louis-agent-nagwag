namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;

/// <summary>
/// Ends a camera program and sees it gone, or keeps the one that wouldn't go, since that one may still hold the
/// camera. A program that can be asked to end is asked first, and killed only when it didn't listen.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class ChildReaper(RpicamLimits limits, TimeProvider clock) : IDisposable
{
    /// <summary>What asks a camera program to end. It reads whole lines, so the line end is part of it.</summary>
    private static readonly ReadOnlyMemory<byte> EndRequest = "x\n"u8.ToArray();

    private readonly Lock _gate = new();
    private bool _disposed;
    private ICameraChild? _kept;

    /// <summary>
    /// Whether a child that couldn't be ended may still run; one seen gone is let go of, and one nobody can tell of
    /// counts as running.
    /// </summary>
    public bool HoldsAChild
    {
        get
        {
            lock (_gate)
            {
                if (_kept is null) return false;
                if (!IsSeenGone(_kept)) return true;
                _kept.Dispose();
                _kept = null;
                return false;
            }
        }
    }

    /// <summary>
    /// Ends this child and answers whether it was seen gone. One that wasn't is kept, and nothing is ever thrown.
    /// </summary>
    public async Task<bool> EndAsync(ICameraChild child)
    {
        // A kill while a camera program still works can leave it stuck in the kernel, so one that can be asked is
        // killed only when it didn't end by itself. Any other has had its own time, or its cap, and is killed at once.
        if (child.Input is { } input && await EndsWhenAskedAsync(child, input))
        {
            child.Dispose();
            return true;
        }

        // The reap bound starts before the kill, so a child that ignores the kill is never waited for past it.
        using var reap = new CancellationTokenSource(limits.ReapBound, clock);
        try
        {
            child.Kill();
            await child.WaitForExitAsync(reap.Token);
        }
        catch (Exception)
        {
            // Out of time, or the system couldn't say: nobody saw it go, so it may still hold the camera.
            Keep(child);
            return false;
        }

        child.Dispose();
        return true;
    }

    /// <summary>
    /// Waits until this child has ended by itself or its time is over, whichever comes first, and answers whether it
    /// was seen to end. Nothing is ever thrown.
    /// </summary>
    public static async Task<bool> EndsByItselfAsync(ICameraChild child, CancellationToken itsTime)
    {
        try
        {
            await child.WaitForExitAsync(itsTime);
            return true;
        }
        catch (Exception)
        {
            // Its time is over, or nobody can say whether it has ended: then the rest of its time goes by.
            var over = Task.Delay(Timeout.InfiniteTimeSpan, itsTime);
            await over.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            return false;
        }
    }

    /// <summary>Lets go of a kept child, and of any that would be kept after.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _kept?.Dispose();
            _kept = null;
        }
    }

    /// <summary>Asks this child once to end, and answers whether it did within the ask bound.</summary>
    private async Task<bool> EndsWhenAskedAsync(ICameraChild child, Stream input)
    {
        // The bound starts before the asking, so a write that never comes back takes no more than its time.
        using var asked = new CancellationTokenSource(limits.AskBound, clock);
        try
        {
            // A stream may keep a short text back until it is flushed. The input stays open while the child runs.
            await input.WriteAsync(EndRequest, asked.Token).AsTask().WaitAsync(asked.Token);
            await input.FlushAsync(asked.Token).WaitAsync(asked.Token);
        }
        catch (Exception)
        {
            // It counts as asked: the child may be healthy, or be ending by itself, so it keeps its time.
        }

        return await EndsByItselfAsync(child, asked.Token);
    }

    /// <summary>Whether the system says this child has gone; when it can't say, it may still be there.</summary>
    private static bool IsSeenGone(ICameraChild child)
    {
        try
        {
            return child.HasExited;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Holds on to a child that couldn't be ended, or lets it go once disposed.</summary>
    private void Keep(ICameraChild child)
    {
        lock (_gate)
        {
            if (_disposed) child.Dispose();
            else _kept = child;
        }
    }
}
