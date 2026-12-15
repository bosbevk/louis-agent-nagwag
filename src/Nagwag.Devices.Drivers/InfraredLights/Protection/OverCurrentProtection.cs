using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.History.Trips;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.InfraredLights.Time;

namespace Nagwag.Devices.Drivers.InfraredLights.Protection;

/// <summary>Trips the lights when, while they may be on, they draw more current than their limit.</summary>
internal sealed class OverCurrentProtection(ILightsHardware hardware, TripRecorder recorder, ProtectionState state)
{
    /// <summary>Looks at one pass's reading, under the driver's turn, and trips on a current over its limit.</summary>
    public async Task InspectAsync(LightsReading reading, RunningTime now, List<ProtectionNote> notes,
        CancellationToken cancellationToken)
    {
        var current = reading.CurrentAmps;
        if (!state.MayBeOn || !current.IsMeasured || !current.IsAbove(hardware.Limits.CurrentLimitAmps))
            return;

        await recorder.TripAsync(
            TripKind.OverCurrent, ProtectionCause.OverCurrentTrip, reading, now, notes, cancellationToken);
    }
}
