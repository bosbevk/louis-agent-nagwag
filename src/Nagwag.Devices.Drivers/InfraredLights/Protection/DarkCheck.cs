using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.Notes;

namespace Nagwag.Devices.Drivers.InfraredLights.Protection;

/// <summary>
/// Checks, while the lights are meant to be dark, that they are: an output that reads back on, or draws more than a
/// dark output may, is a fault of the hardware, inhibited at once and saved as a lockout when there is a history.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class DarkCheck(ILightsHardware hardware, ProtectionState state, TimeProvider time)
{
    private bool _found;

    /// <summary>Looks at one pass's reading, under the driver's turn, and reads the output back to be sure.</summary>
    public async Task InspectAsync(LightsReading reading, List<ProtectionNote> notes,
        CancellationToken cancellationToken)
    {
        if (state.MayBeOn || _found)
            return;

        // A read-back that fails or hangs loses sight of the lights, which refuses on; dark, nothing is inhibited.
        if (await ReadBackAsync(cancellationToken) is not { } output)
        {
            if (state.LoseMonitoring(out _))
                notes.Add(new ProtectionNote(ProtectionCause.MonitoringLost));
            return;
        }

        if (output == LightsOutput.Off && !reading.CurrentAmps.IsAbove(hardware.Limits.DarkCurrentAmps))
            return;

        _found = true;
        state.MarkInhibited();
        hardware.AssertInhibit();
        state.Keep(new PartFailedException(DevicePart.InfraredLights, PartReason.HardwareFault));
        notes.Add(new ProtectionNote(ProtectionCause.LitWhileOff));
        if (state.History is { } history)
            state.SaveProtecting(history with { Lockout = ProtectionCause.LitWhileOff }, notes);
    }

    /// <summary>Reads the output back within a read's deadline; one that fails or hangs answers nothing.</summary>
    private async Task<LightsOutput?> ReadBackAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await hardware.ReadOutputAsync(cancellationToken)
                .WaitAsync(hardware.Limits.ReadDeadline, time, cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }
}
