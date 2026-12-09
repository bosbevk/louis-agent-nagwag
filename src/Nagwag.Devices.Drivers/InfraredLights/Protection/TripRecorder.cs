using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.History;
using Nagwag.Devices.Drivers.InfraredLights.History.Trips;
using Nagwag.Devices.Drivers.InfraredLights.Loop;
using Nagwag.Devices.Drivers.InfraredLights.Notes;

namespace Nagwag.Devices.Drivers.InfraredLights.Protection;

/// <summary>
/// Trips the lights, the same way for every kind of trip: dark first, the trip saved before anything can clear it,
/// the window's last trip a lockout, and only then the marker cleared.
/// </summary>
internal sealed class TripRecorder(ILightsHardware hardware, LightsSwitch lightsSwitch, ProtectionState state)
{
    /// <summary>Trips the lights for this reading, under the driver's turn, noting it as this cause.</summary>
    public async Task TripAsync(TripKind kind, ProtectionCause cause, LightsReading reading, RunningTime now,
        List<ProtectionNote> notes, CancellationToken cancellationToken)
    {
        // Dark first. An output that can't be proved off is inhibited, for good, and keeps its marker.
        var provedOff = await lightsSwitch.TryEstablishOffAsync(cancellationToken);
        if (!provedOff)
        {
            state.MarkInhibited();
            hardware.AssertInhibit();
        }

        // The trip is saved with the marker still set, so whichever file a failed save leaves, a start locks out.
        if (!Save(state.History!, kind, cause, now, notes))
            return;
        if (provedOff && state.History is { MayBeOn: true } tripped)
            state.SaveProtecting(tripped.SwitchedOff(reading.BoardCelsius, hardware.Limits.ClearingCelsius), notes);
    }

    /// <summary>
    /// Saves one more trip of this kind on the given history, with the lockout if it is the window's last, and
    /// answers whether the save held.
    /// </summary>
    public bool Save(ProtectionHistory from, TripKind kind, ProtectionCause cause, RunningTime now,
        List<ProtectionNote> notes)
    {
        var limits = hardware.Limits;
        var tripped = from.WithTrip(new TripRecord(kind, now), limits.TripWindow);
        var lockout = kind == TripKind.OverCurrent ? ProtectionCause.RepeatedOverCurrent : ProtectionCause.RepeatedHeat;
        var repeated = tripped.CountOf(kind) >= limits.TripsToLockout;
        if (repeated)
            tripped = tripped with { Lockout = lockout };

        notes.Add(new ProtectionNote(cause));
        if (!state.SaveProtecting(tripped, notes))
            return false;

        if (repeated)
            state.LockOut(lockout, notes);
        return true;
    }
}
