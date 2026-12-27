using Nagwag.Devices.Drivers.Camera.Heat.Hardware;

namespace Nagwag.Devices.Drivers.Camera.Heat.Power;

/// <summary>
/// Tells the one who asks whether the camera has its power, at most 2 seconds later. A switch that can't be read gives
/// "not known", and never "off".
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class CameraPowerReader(ICameraPower power, TimeProvider clock)
{
    // The read itself, which may hang long after it was given up on.
    private Task _lastRead = Task.CompletedTask;

    /// <summary>
    /// Reads the switch once, and nobody knows while an older read still hangs. Whoever asks waits for the answer
    /// before asking again.
    /// </summary>
    public async Task<CameraPowerStatus> ReadStatusAsync(CancellationToken cancellationToken)
    {
        // The kernel may hold a read for good, so no other is begun beside it.
        if (!_lastRead.IsCompleted) return CameraPowerStatus.NotKnown;

        // Counted from before the read, however long it takes to get a thread.
        using var deadline = new CancellationTokenSource(HeatLimits.PowerReadDeadline, clock);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);

        var token = ending.Token;
        var read = Task.Run(() => power.ReadStatusAsync(token), CancellationToken.None);
        _lastRead = SeeTheEndOfAsync(read);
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

    /// <summary>Waits for the read to end, however it ends, long after it was given up on if need be.</summary>
    private static async Task SeeTheEndOfAsync(Task read) =>
        await read.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
}
