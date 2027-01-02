namespace Nagwag.Packs.Watch.Movements.Keeping;

/// <summary>
/// Has whoever brings a photo wait until it is on the disk, so the rest stays with the Eye meanwhile. A disk that hangs
/// holds them up once, and then the photos wait for it here.
/// </summary>
/// <param name="clock">The steady time.</param>
internal sealed class DiskWait(TimeProvider clock)
{
    /// <summary>
    /// The longest anybody waits. The Eye has room for about seven seconds of photos, and its watch holds for ten.
    /// </summary>
    public static TimeSpan Longest { get; } = TimeSpan.FromSeconds(5);

    /// <summary>The write that took too long; it is over once the disk goes on.</summary>
    private volatile Task _hanging = Task.CompletedTask;

    /// <summary>Waits for this write, unless the disk hangs. It never says how the write went.</summary>
    public async Task WaitAsync(Task written, CancellationToken stop)
    {
        if (written.IsCompleted || !_hanging.IsCompleted) return;

        await written.WaitAsync(Longest, clock, stop).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!written.IsCompleted && !stop.IsCancellationRequested) _hanging = written;
    }
}
