using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.History;
using Nagwag.Devices.Drivers.InfraredLights.History.Trips;
using Nagwag.Devices.Drivers.InfraredLights.Loop;
using Nagwag.Devices.Drivers.InfraredLights.Notes;

namespace Nagwag.Devices.Drivers.InfraredLights.Protection;

/// <summary>
/// Holds the lights off while the board is too hot: a counted trip when the lights may be the cause, an ambient hold,
/// never saved or counted, when the weather is. Either clears only after verified cooling and a continuous hold.
/// </summary>
internal sealed class HeatProtection(ILightsHardware hardware, TripRecorder recorder, ProtectionState state)
{
    private RunningTime? _coolSince;

    /// <summary>
    /// A start that finds cooling after use open counts it as one heat trip, whatever its first reading, so a trip
    /// whose save was lost in the cooling tail is never missed.
    /// </summary>
    public void CountInterruptedCooling(ProtectionHistory history, RunningTime now, List<ProtectionNote> notes) =>
        recorder.Save(history with { CoolingOpen = false }, TripKind.Heat, ProtectionCause.CoolingInterrupted, now,
            notes);

    /// <summary>Looks at one reading, under the driver's turn: a trip or a hold when hot, clearing when cool.</summary>
    public async Task InspectAsync(LightsReading reading, RunningTime now, List<ProtectionNote> notes,
        CancellationToken cancellationToken)
    {
        var limits = hardware.Limits;
        var board = reading.BoardCelsius;
        var history = state.History;
        if (board.IsAbove(limits.HeatTripCelsius))
        {
            await OverheatAsync(reading, history, now, notes, cancellationToken);
            return;
        }

        // The first reading below clearing closes cooling after use; a save that fails leaves it open on the disk.
        var cool = board.IsBelow(limits.ClearingCelsius);
        if (cool && history is { CoolingOpen: true })
            state.SaveProtecting(history with { CoolingOpen = false }, notes);

        Cool(cool, now, notes);
    }

    /// <summary>Trips when the lights may be the cause, else holds for the weather; a latch stays one.</summary>
    private async Task OverheatAsync(LightsReading reading, ProtectionHistory? history, RunningTime now,
        List<ProtectionNote> notes, CancellationToken cancellationToken)
    {
        _coolSince = null;
        if (history is { HeatLatched: true })
            return;

        if (history is { MayHaveHeated: true })
        {
            await recorder.TripAsync(TripKind.Heat, ProtectionCause.HeatTrip, reading, now, notes, cancellationToken);
            return;
        }

        if (state.HoldForAmbient())
            notes.Add(new ProtectionNote(ProtectionCause.AmbientHold));
    }

    /// <summary>Counts a continuous cool hold, and clears the heat that holds once it has lasted long enough.</summary>
    private void Cool(bool cool, RunningTime now, List<ProtectionNote> notes)
    {
        if (!cool || !state.IsHeatHeld)
        {
            _coolSince = null;
            return;
        }

        _coolSince ??= now;
        if (now.Total - _coolSince.Value.Total < hardware.Limits.ClearingHold)
            return;

        // Cooled and held: the hold lets go, and a latch clears with a save, the LEDs left off.
        _coolSince = null;
        state.ReleaseAmbient();
        if (state.History is { HeatLatched: true } latched)
            state.SaveProtecting(latched with { HeatLatched = false }, notes);
    }
}
