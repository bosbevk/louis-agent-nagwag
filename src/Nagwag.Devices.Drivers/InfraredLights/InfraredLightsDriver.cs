using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.History;
using Nagwag.Devices.Drivers.InfraredLights.Loop;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.InfraredLights.Protection;

namespace Nagwag.Devices.Drivers.InfraredLights;

/// <summary>
/// The camera's 940 nm lights, protected: it proves the output dark before it trusts anything, keeps its lockouts in
/// a history that survives a restart, and answers its health from memory at once, whatever it is busy with.
/// </summary>
/// <remarks>
/// Ports and Adapters: the protection is written once here, over <see cref="ILightsHardware"/>, so the pretend lights
/// and the real board run the very same code. Every save and every switch takes the driver's one turn, so two never
/// overlap, while the health check and the inhibit take none.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class InfraredLightsDriver : IInfraredLights, IQualifies, IRecommissions, IAsyncDisposable
{
    private readonly SemaphoreSlim _turn = new(1, 1);
    private readonly ILightsHardware _hardware;
    private readonly HistoryStore _store;
    private readonly ProtectionState _state;
    private readonly IProtectionJournal _journal;
    private readonly LightsSwitch _switch;
    private readonly OverCurrentProtection _overCurrent;
    private readonly HeatProtection _heat;
    private readonly ExposureWatch _exposure;
    private readonly LightsMonitor _monitor;

    /// <summary>A driver over this hardware, keeping its history here, noting what it does to this journal.</summary>
    public InfraredLightsDriver(
        ILightsHardware hardware, HistoryLocation location, IProtectionJournal journal, TimeProvider time)
    {
        _hardware = hardware;
        _store = new HistoryStore(location);
        _state = new ProtectionState(_store);
        _journal = journal;
        _switch = new LightsSwitch(hardware);
        var recorder = new TripRecorder(hardware, _switch, _state);
        _overCurrent = new OverCurrentProtection(hardware, recorder, _state);
        _heat = new HeatProtection(hardware, recorder, _state);
        _exposure = new ExposureWatch(hardware, _state);
        _monitor = new LightsMonitor(hardware, _state, _turn, time, Deliver, InspectAsync);
    }

    /// <summary>Whether qualification finished in time, so the driver may act on what it read.</summary>
    public bool IsQualified => _state.Qualified;

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>([_state.Health]);

    /// <inheritdoc />
    public async Task QualifyAsync(CancellationToken cancellationToken)
    {
        var notes = new List<ProtectionNote>();
        await _turn.WaitAsync(cancellationToken);
        try
        {
            await RunAsync(() => _switch.EstablishOffAsync(cancellationToken));
            LightsReading? first = null;
            await RunAsync(async () => first = await _monitor.ReadFirstAsync(cancellationToken));
            ReadHistory(notes, cancellationToken);
            await InspectAsync(first!, _monitor.RunningTime, notes, cancellationToken);

            // A start the caller gave up on counts for nothing, however well it went, and starts no loop.
            cancellationToken.ThrowIfCancellationRequested();
            _state.MarkQualified();
            _monitor.Start();
        }
        finally
        {
            _turn.Release();
            Deliver(notes);
        }
    }

    /// <inheritdoc />
    public async Task TurnOnAsync(CancellationToken cancellationToken)
    {
        var notes = new List<ProtectionNote>();
        await _turn.WaitAsync(cancellationToken);
        try
        {
            _state.ThrowUnlessOnMayGoAhead();

            // The marker is on the disk before the LEDs can light, so a power cut while they are lit is never missed.
            var history = _state.History!;
            if (!history.MayBeOn && !_state.SaveProtecting(history with { MayBeOn = true }, notes))
                throw new PartFailedException(DevicePart.InfraredLights, PartReason.ProtectionLockout);

            // Last before the switch, on asks for itself whether the loop still watches: the watchdog may not have
            // ticked yet. A watchdog that fires after this finds the lights may be on and asserts the inhibit.
            _state.ThrowUnlessOnMayGoAhead();
            if (!_monitor.IsFresh)
                throw new PartFailedException(DevicePart.InfraredLights, PartReason.NoResponse);

            await RunAsync(() => _hardware.SwitchAsync(LightsOutput.On, cancellationToken));
        }
        finally
        {
            _turn.Release();
            Deliver(notes);
        }
    }

    /// <inheritdoc />
    public async Task TurnOffAsync(CancellationToken cancellationToken)
    {
        var notes = new List<ProtectionNote>();
        await _turn.WaitAsync(cancellationToken);
        try
        {
            await RunAsync(() => _switch.EstablishOffAsync(cancellationToken));

            // The marker is cleared only once the output is proved dark; a save that fails leaves it set.
            var history = _state.History;
            var clearing = _hardware.Limits.ClearingCelsius;
            if (history is { MayBeOn: true } &&
                !_state.SaveProtecting(history.SwitchedOff(_monitor.LastBoardCelsius, clearing), notes))
                throw new PartFailedException(DevicePart.InfraredLights, PartReason.ProtectionLockout);
        }
        finally
        {
            _turn.Release();
            Deliver(notes);
        }
    }

    /// <inheritdoc />
    public void AssertInhibit()
    {
        _state.MarkInhibited();
        _hardware.AssertInhibit();
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    /// <inheritdoc />
    async Task<RecommissioningAnswer> IRecommissions.RecommissionAsync(CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken);
        try
        {
            if (_store.HasAny)
                return RecommissioningAnswer.Failed;

            await _switch.EstablishOffAsync(cancellationToken);
            var installed = ProtectionHistory.Installed;
            _store.Save(new CommitRecord(installed.Generation, Committed: false));
            _store.Save(installed);
            _store.Save(new CommitRecord(installed.Generation, Committed: true));
            return RecommissioningAnswer.Done;
        }
        catch (Exception failure) when (IsHardwareOrDisk(failure))
        {
            return RecommissioningAnswer.Failed;
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>Stops the loop and its watchdog, so nothing the driver started outlives it.</summary>
    public ValueTask DisposeAsync() => _monitor.DisposeAsync();

    /// <summary>Reads the history a start may trust, and holds the lockout it finds or its failure means.</summary>
    private void ReadHistory(List<ProtectionNote> notes, CancellationToken cancellationToken)
    {
        if (!_store.TryReadTrusted(out var history, out var failure))
        {
            _state.LockOut(failure, notes);
            return;
        }

        _state.Trust(history);
        _monitor.Resume(history.RunningTime);
        if (history.Lockout is { } held)
        {
            _state.LockOut(held, notes);
            return;
        }

        // The lights may have been on when the program last stopped: locked out, and saved so it holds.
        if (history.MayBeOn)
        {
            _state.LockOut(ProtectionCause.InterruptedSession, notes);
            _state.SaveProtecting(history with { Lockout = ProtectionCause.InterruptedSession }, notes);
            return;
        }

        // Cooling after use left open counts as one heat trip, whatever the first reading shows.
        if (history.CoolingOpen)
            _heat.CountInterruptedCooling(history, _monitor.RunningTime, notes);

        // One over-current clears here, still counted; never for a start its caller has given up on.
        history = _state.History!;
        if (!history.OverCurrentLatched || history.Lockout is not null)
            return;
        cancellationToken.ThrowIfCancellationRequested();
        _state.SaveProtecting(history with { OverCurrentLatched = false }, notes);
    }

    /// <summary>Hands one pass's reading to each protection, under the pass's turn, over-current first.</summary>
    private async Task InspectAsync(LightsReading reading, RunningTime now, List<ProtectionNote> notes,
        CancellationToken cancellationToken)
    {
        await _overCurrent.InspectAsync(reading, now, notes, cancellationToken);
        await _heat.InspectAsync(reading, now, notes, cancellationToken);
        _exposure.Inspect(reading, now, notes);
    }

    /// <summary>Runs a call on the hardware, keeping a fault it reports as the lights' health.</summary>
    private async Task RunAsync(Func<Task> call)
    {
        try
        {
            await call();
        }
        catch (PartFailedException failed)
        {
            _state.Keep(failed);
            throw;
        }
    }

    /// <summary>Sends each note once protection is settled; a journal that throws can't undo what was done.</summary>
    private void Deliver(List<ProtectionNote> notes)
    {
        foreach (var note in notes)
        {
            try
            {
                _journal.Write(note);
            }
            catch (Exception)
            {
                // The journal is the program's; whatever it does wrong, the lights are already safe and saved.
            }
        }
    }

    /// <summary>A failure of the hardware or the disk, which protection answers, not a mistake in the code.</summary>
    private static bool IsHardwareOrDisk(Exception failure) =>
        failure is IOException or PartFailedException or PlatformNotSupportedException or UnauthorizedAccessException;
}
