namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

/// <summary>
/// Ends a still's child and sees it gone, or keeps the one that wouldn't go, since that one may still hold the camera.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class ChildReaper(TimeSpan reapBound, TimeProvider clock) : IDisposable
{
    private readonly Lock _gate = new();
    private bool _disposed;
    private IStillChild? _kept;

    /// <summary>Whether a child that couldn't be ended may still run; one seen gone is let go of.</summary>
    public bool HoldsAChild
    {
        get
        {
            lock (_gate)
            {
                if (_kept is not { HasExited: true }) return _kept is not null;
                _kept.Dispose();
                _kept = null;
                return false;
            }
        }
    }

    /// <summary>
    /// Kills this child and answers whether it was gone within the reap bound. One that wasn't is kept, and nothing
    /// is ever thrown.
    /// </summary>
    public async Task<bool> EndAsync(IStillChild child)
    {
        // The reap bound starts before the kill, so a child that ignores the kill is never waited for past it.
        using var reap = new CancellationTokenSource(reapBound, clock);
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

    /// <summary>Holds on to a child that couldn't be ended, or lets it go once disposed.</summary>
    private void Keep(IStillChild child)
    {
        lock (_gate)
        {
            if (_disposed) child.Dispose();
            else _kept = child;
        }
    }
}
