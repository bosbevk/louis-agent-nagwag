using Nagwag.Devices.Drivers.Camera.Heat.Hardware;

namespace Nagwag.Devices.Drivers.Camera.Heat.Power;

/// <summary>
/// Tells the one who asks whether the camera has its power, at most 2 seconds later. A switch that can't be read gives
/// "not known", and never "off".
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class CameraPowerReader(ICameraPower power, TimeProvider clock)
{
    private readonly Lock _gate = new();

    // The read itself, which may hang long after it was given up on.
    private Task _lastRead = Task.CompletedTask;

    /// <summary>
    /// Reads the switch once. Whoever asks while another read is still out, one that hangs too, hears that nobody
    /// knows.
    /// </summary>
    public async Task<CameraPowerStatus> ReadStatusAsync(CancellationToken cancellationToken)
    {
        // Counted from before the read, however long it takes to get a thread.
        using var deadline = new CancellationTokenSource(HeatLimits.PowerReadDeadline, clock);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);

        var token = ending.Token;
        if (BeginUnlessOneIsOut(token) is not { } read) return CameraPowerStatus.NotKnown;

        try
        {
            return await read.WaitAsync(token);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Too late, or thrown by a switch that shouldn't: no answer, whichever it was.
            return CameraPowerStatus.NotKnown;
        }
    }

    /// <summary>Begins a read on a thread of its own, or none while another is still out.</summary>
    private Task<CameraPowerStatus>? BeginUnlessOneIsOut(CancellationToken token)
    {
        lock (_gate)
        {
            // The kernel may hold a read for good, so no other is begun beside it.
            if (!_lastRead.IsCompleted) return null;

            // The read itself is kept, so it is over for the next who asks as soon as anybody has its answer.
            var read = Task.Run(() => power.ReadStatusAsync(token), CancellationToken.None);
            _lastRead = read;
            _ = SeeTheEndOfAsync(read);
            return read;
        }
    }

    /// <summary>Waits for the read to end, however it ends, long after it was given up on if need be.</summary>
    private static async Task SeeTheEndOfAsync(Task read) =>
        await read.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
}
