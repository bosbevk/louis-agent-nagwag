using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.Notes;

namespace Nagwag.Devices.Drivers.InfraredLights.Protection;

/// <summary>
/// Checks, while the lights are meant to be dark, that they are: an output that reads back on, or draws more than a
/// dark output may, is a fault of the hardware, inhibited at once and saved as a lockout when there is a history; an
/// output it can't read back for longer than the stale age is inhibited too.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class DarkCheck(
    ILightsHardware hardware, ProtectionState state, InhibitLatch inhibit, TimeProvider time)
{
    private bool _found;
    private long? _failingSince;
    private Task? _hanging;

    /// <summary>
    /// Looks at one pass's reading, under the driver's turn: current past the dark limit is a fault on its own, and
    /// otherwise the output is read back to be sure.
    /// </summary>
    public async Task InspectAsync(LightsReading reading, List<ProtectionNote> notes,
        CancellationToken cancellationToken)
    {
        if (state.MayBeOn || _found)
            return;

        // A current measured past the dark limit needs no read-back to prove the fault, so a failing one can't delay
        // it.
        if (reading.CurrentAmps.IsAbove(hardware.Limits.DarkCurrentAmps))
        {
            Found(notes);
            return;
        }

        if (await ReadBackAsync(cancellationToken) is not { } output)
        {
            LoseSight(notes);
            return;
        }

        _failingSince = null;
        if (output == LightsOutput.On)
            Found(notes);
    }

    /// <summary>
    /// Lights lit while they should be dark: a fault of the hardware, inhibited, noted, and saved as a lockout when
    /// there is a history.
    /// </summary>
    private void Found(List<ProtectionNote> notes)
    {
        _found = true;
        inhibit.TryAssert(notes);
        state.Keep(new PartFailedException(DevicePart.InfraredLights, PartReason.HardwareFault));
        notes.Add(new ProtectionNote(ProtectionCause.LitWhileOff));
        if (state.History is { } history)
            state.SaveProtecting(history with { Lockout = ProtectionCause.LitWhileOff }, notes);
    }

    /// <summary>
    /// A read-back that failed loses sight of the lights, which refuses on. A glitch inhibits nothing, since nothing
    /// is lit, but read-backs failing for longer than the stale age assert the inhibit, so a bus that is gone fails
    /// closed.
    /// </summary>
    private void LoseSight(List<ProtectionNote> notes)
    {
        if (state.LoseMonitoring(out _))
            notes.Add(new ProtectionNote(ProtectionCause.MonitoringLost));

        // Measured on the steady clock from the first failure in a row; a read-back that answers starts it again.
        _failingSince ??= time.GetTimestamp();
        if (time.GetElapsedTime(_failingSince.Value) > hardware.Limits.StaleAge)
            inhibit.TryAssert(notes);
    }

    /// <summary>
    /// Reads the output back within a read's deadline; one that fails or hangs answers nothing, and while one walked
    /// away from still hangs no other is started, so read-backs never pile up on hardware that doesn't answer.
    /// </summary>
    private async Task<LightsOutput?> ReadBackAsync(CancellationToken cancellationToken)
    {
        if (_hanging is { IsCompleted: false })
            return null;

        Task<LightsOutput>? readBack = null;
        try
        {
            readBack = hardware.ReadOutputAsync(cancellationToken);
            return await readBack.WaitAsync(hardware.Limits.ReadDeadline, time, cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            _hanging = readBack;
            return null;
        }
    }
}
