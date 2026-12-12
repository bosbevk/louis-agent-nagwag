using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.History;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Storage.Failures;

namespace Nagwag.Devices.Drivers.InfraredLights.Commissioning;

/// <summary>
/// A person's reset of the lights' protection, under the driver's turn and in a fixed order: the output off, the
/// hardware checked safe, the old history kept in an audit file, a new generation saved, and only then every lockout
/// cleared. From an empty folder it is installation, after the same check. It never lights the LEDs.
/// </summary>
internal sealed class Recommissioning(
    ILightsHardware hardware, LightsSwitch lightsSwitch, HistoryStore store, ProtectionState state, TimeProvider time)
{
    /// <summary>Recommissions, or installs, and answers what it came to, noting it.</summary>
    public async Task<RecommissioningAnswer> RunAsync(List<ProtectionNote> notes, CancellationToken cancellationToken)
    {
        try
        {
            // Nothing is written with no folder to write to, nor for hardware that isn't safe.
            if (!store.IsNamed)
                return Failed(notes);
            var reading = await SafeReadingAsync(cancellationToken);
            if (reading is null)
                return Failed(notes);
            if (!store.HasAny)
                return Install(notes);

            var replaced = store.LastGeneration();
            store.SaveAudit(replaced);
            var renewed = Renewed(replaced + 1, reading);

            // The record names the new generation, pending, before the history is touched, so every failure from
            // here leaves a start locked out, recommissioning unconfirmed, until the committed record is durable.
            store.Save(new CommitRecord(renewed.Generation, Committed: false));
            store.Save(renewed);
            return Commit(renewed, notes);
        }
        catch (Exception failure) when (IsHardwareOrDisk(failure))
        {
            return Failed(notes, failure);
        }
    }

    /// <summary>
    /// Saves the record as committed, then clears every lockout. When only its folder sync failed, the record may be
    /// either on the disk, so the lockout stays and the next start's read is the outcome.
    /// </summary>
    private RecommissioningAnswer Commit(ProtectionHistory renewed, List<ProtectionNote> notes)
    {
        try
        {
            store.Save(new CommitRecord(renewed.Generation, Committed: true));
        }
        catch (ReplaceFailedException failure) when (failure.IsDurableStateUncertain)
        {
            notes.Add(new ProtectionNote(ProtectionCause.RecommissioningUncertain, failure));
            return RecommissioningAnswer.Uncertain;
        }

        state.Recommissioned(renewed);
        notes.Add(new ProtectionNote(ProtectionCause.Recommissioned));
        return RecommissioningAnswer.Done;
    }

    /// <summary>
    /// The one way a history is made, once the hardware checked safe: the first generation, pending, then committed,
    /// then taken up by the running driver.
    /// </summary>
    private RecommissioningAnswer Install(List<ProtectionNote> notes)
    {
        var installed = ProtectionHistory.Installed;
        store.Save(new CommitRecord(installed.Generation, Committed: false));
        store.Save(installed);
        store.Save(new CommitRecord(installed.Generation, Committed: true));
        state.Recommissioned(installed);
        notes.Add(new ProtectionNote(ProtectionCause.Installed));
        return RecommissioningAnswer.Done;
    }

    /// <summary>
    /// The output proved off, then a reading in time that is measured and within every limit; anything else is unsafe.
    /// </summary>
    private async Task<LightsReading?> SafeReadingAsync(CancellationToken cancellationToken)
    {
        await lightsSwitch.EstablishOffAsync(cancellationToken);
        var limits = hardware.Limits;
        var reading = await hardware.ReadAsync(cancellationToken)
            .WaitAsync(limits.ReadDeadline, time, cancellationToken);
        var board = reading.BoardCelsius;
        var current = reading.CurrentAmps;
        var safe = board.IsMeasured && !board.IsAbove(limits.HeatTripCelsius) && current.IsMeasured &&
                   !current.IsAbove(limits.CurrentLimitAmps);
        return safe ? reading : null;
    }

    /// <summary>
    /// The new generation: off, nothing latched or locked, no trips, and cooling open unless the board reads cool; the
    /// running time and the exposure record carry on.
    /// </summary>
    private ProtectionHistory Renewed(int generation, LightsReading reading)
    {
        var old = store.TryReadHistory(out var read) ? read : ProtectionHistory.Installed;
        var renewed = ProtectionHistory.Installed with
        {
            Generation = generation,
            RunningTime = old.RunningTime,
            Exposure = old.Exposure
        };
        return renewed.SwitchedOff(reading.BoardCelsius, hardware.Limits.ClearingCelsius);
    }

    /// <summary>Nothing cleared, noted as a failed recommissioning.</summary>
    private static RecommissioningAnswer Failed(List<ProtectionNote> notes, Exception? failure = null)
    {
        notes.Add(new ProtectionNote(ProtectionCause.RecommissioningFailed, failure));
        return RecommissioningAnswer.Failed;
    }

    /// <summary>A failure of the hardware or the disk, which it answers, not a mistake in the code.</summary>
    private static bool IsHardwareOrDisk(Exception failure) =>
        failure is IOException or TimeoutException or PartFailedException or PlatformNotSupportedException
            or UnauthorizedAccessException;
}
