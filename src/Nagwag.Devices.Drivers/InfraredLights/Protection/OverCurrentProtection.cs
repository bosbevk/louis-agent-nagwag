using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.History.Trips;
using Nagwag.Devices.Drivers.InfraredLights.Loop;
using Nagwag.Devices.Drivers.InfraredLights.Notes;

namespace Nagwag.Devices.Drivers.InfraredLights.Protection;

/// <summary>
/// Trips the lights when they draw more current than their limit: off at once, the trip saved before anything can
/// clear it, and too many trips in the window a lockout.
/// </summary>
internal sealed class OverCurrentProtection(ILightsHardware hardware, LightsSwitch lightsSwitch, ProtectionState state)
{
    /// <summary>Looks at one pass's reading, under the driver's turn, and trips on a current over its limit.</summary>
    public async Task InspectAsync(LightsReading reading, RunningTime now, List<ProtectionNote> notes,
        CancellationToken cancellationToken)
    {
        var limits = hardware.Limits;
        if (!state.MayBeOn || !reading.CurrentAmps.IsMeasured || !reading.CurrentAmps.IsAbove(limits.CurrentLimitAmps))
            return;

        // Dark first. An output that can't be proved off is inhibited, for good, and keeps its marker.
        var provedOff = await lightsSwitch.TryEstablishOffAsync(cancellationToken);
        if (!provedOff)
        {
            state.MarkInhibited();
            hardware.AssertInhibit();
        }

        // The trip is saved with the marker still set, so whichever file a failed save leaves, a start locks out.
        var tripped = state.History!.WithTrip(new TripRecord(TripKind.OverCurrent, now), limits.TripWindow) with
        {
            OverCurrentLatched = true
        };
        var repeated = tripped.CountOf(TripKind.OverCurrent) >= limits.TripsToLockout;
        if (repeated)
            tripped = tripped with { Lockout = ProtectionCause.RepeatedOverCurrent };

        notes.Add(new ProtectionNote(ProtectionCause.OverCurrentTrip));
        if (!state.SaveProtecting(tripped, notes))
            return;

        if (repeated)
            state.LockOut(ProtectionCause.RepeatedOverCurrent, notes);
        if (provedOff)
            state.SaveProtecting(tripped with { MayBeOn = false }, notes);
    }
}
