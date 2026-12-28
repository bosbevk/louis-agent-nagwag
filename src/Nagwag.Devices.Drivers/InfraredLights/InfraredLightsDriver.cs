using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Drivers.InfraredLights.Commissioning;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.History;
using Nagwag.Devices.Drivers.InfraredLights.Loop;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.InfraredLights.Protection;
using Nagwag.Devices.Drivers.InfraredLights.Time;

namespace Nagwag.Devices.Drivers.InfraredLights;

/// <summary>
/// The camera's 940 nm lights, protected: it proves the output dark before it trusts anything, keeps its lockouts in
/// a history that survives a restart, and answers its health from memory at once, whatever it is busy with.
/// </summary>
/// <remarks>
/// Ports and Adapters: the protection is written once here, over <see cref="ILightsHardware"/>, so the pretend lights
/// and the real board run the very same code. Every save, switch and read-back takes the driver's one turn, so two
/// never overlap, while the health check and the inhibit take none. Bulkhead: an operation also takes a one-slot gate
/// of callers first, so between two stamps the turn is held by at most one pass and one operation, each bounded by
/// its deadlines, and a pass never waits behind a queue of them, whatever order the turn lets its waiters in.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class InfraredLightsDriver : IInfraredLights, IQualifies, IRecommissions, IAsyncDisposable
{
    private readonly SemaphoreSlim _callers = new(1, 1);
    private readonly SemaphoreSlim _turn = new(1, 1);
    private readonly ILightsHardware _hardware;
    private readonly HistoryStore _store;
    private readonly ProtectionState _state;
    private readonly IProtectionJournal _journal;
    private readonly InhibitLatch _inhibit;
    private readonly LightsSwitch _switch;
    private readonly DarkCheck _dark;
    private readonly OverCurrentProtection _overCurrent;
    private readonly HeatProtection _heat;
    private readonly ExposureWatch _exposure;
    private readonly LightsMonitor _monitor;
    private readonly OnAdmission _admission;
    private readonly Recommissioning _recommissioning;

    /// <summary>A driver over this hardware, keeping its history here, noting what it does to this journal.</summary>
    public InfraredLightsDriver(
        ILightsHardware hardware, HistoryLocation location, IProtectionJournal journal, TimeProvider time)
    {
        _hardware = hardware;
        _store = new HistoryStore(location);
        _state = new ProtectionState(_store);
        _journal = journal;
        _inhibit = new InhibitLatch(hardware, _state);
        _switch = new LightsSwitch(hardware, _inhibit, time);
        _dark = new DarkCheck(hardware, _switch, _state, _inhibit, time);
        var recorder = new TripRecorder(hardware, _switch, _state);
        _overCurrent = new OverCurrentProtection(hardware, recorder, _state);
        _heat = new HeatProtection(hardware, recorder, _state);
        _exposure = new ExposureWatch(hardware, _state);
        _recommissioning = new Recommissioning(hardware, _switch, _store, _state, time);
        _monitor = new LightsMonitor(hardware, _state, _inhibit, _turn, time, Deliver, InspectAsync);
        _admission = new OnAdmission(_state, _switch, _monitor);
    }

    /// <summary>Whether qualification finished in time, so the driver may act on what it read.</summary>
    public bool IsQualified => _state.Qualified;

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>([_state.Health]);

    /// <inheritdoc />
    public Task QualifyAsync(CancellationToken cancellationToken) =>
        InTurnAsync(async notes =>
        {
            await RunAsync(() => _switch.EstablishOffAsync(cancellationToken));
            LightsReading? first = null;
            await RunAsync(async () => first = await _monitor.ReadFirstAsync(notes, cancellationToken));
            ReadHistory(notes, cancellationToken);
            await InspectAsync(first!, _monitor.RunningTime, notes, cancellationToken);

            // A start the caller gave up on counts for nothing, however well it went, and starts no loop. The watch
            // begins before the lights may say that they are ok, so none are ever ok with nothing watching them.
            cancellationToken.ThrowIfCancellationRequested();
            _monitor.Start();
            _state.MarkQualified();
        }, cancellationToken);

    /// <inheritdoc />
    public Task TurnOnAsync(CancellationToken cancellationToken) =>
        InTurnAsync(async notes =>
        {
            _admission.Admit(notes, cancellationToken);
            await RunAsync(_switch.SwitchOnAsync);
        }, cancellationToken);

    /// <inheritdoc />
    public Task TurnOffAsync(CancellationToken cancellationToken) =>
        InTurnAsync(async notes =>
        {
            if (!await SwitchOffAsync(notes, cancellationToken))
                throw new PartFailedException(DevicePart.InfraredLights, PartReason.ProtectionLockout);
        }, cancellationToken);

    /// <inheritdoc />
    public Task<LightsOutput> ReadOutputAsync(CancellationToken cancellationToken) =>
        InTurnAsync(async _ =>
        {
            // Asked inside the turn, so a read waiting behind the stop is refused once the stop has run.
            _state.ThrowUnlessReadMayGoAhead();
            return await _switch.ReadBackAsync(cancellationToken) ??
                   throw new PartFailedException(DevicePart.InfraredLights, PartReason.NoResponse);
        }, cancellationToken);

    /// <inheritdoc />
    public LightsSample ReadLatest() => _monitor.ReadLatest();

    /// <inheritdoc />
    public void AssertInhibit() => _inhibit.Assert();

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        // From here no new on is admitted, whether or not the rest of the stop gets its turn.
        _state.MarkStopped();
        if (!_state.Qualified)
            return Task.CompletedTask;

        // A turn not free in time is the caller's bound running out: nothing is saved, and the marker stays as found.
        // The loop ends first, a pass waiting for the turn cancelled with it, so the loop neither reads nor trips
        // after.
        return InTurnAsync(async notes =>
        {
            await _monitor.DisposeAsync();
            await SwitchOffAsync(notes, cancellationToken);
        }, cancellationToken);
    }

    /// <inheritdoc />
    Task<RecommissioningAnswer> IRecommissions.RecommissionAsync(CancellationToken cancellationToken) =>
        InTurnAsync(notes => _recommissioning.RunAsync(notes, cancellationToken), cancellationToken);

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

    /// <summary>
    /// Hands one pass's reading to each protection, under the pass's turn: the dark check first, then over-current.
    /// </summary>
    private async Task InspectAsync(LightsReading reading, RunningTime now, List<ProtectionNote> notes,
        CancellationToken cancellationToken)
    {
        await _dark.InspectAsync(reading, notes, cancellationToken);
        await _overCurrent.InspectAsync(reading, now, notes, cancellationToken);
        await _heat.InspectAsync(reading, now, notes, cancellationToken);
        _exposure.Inspect(reading, now, notes);
    }

    /// <summary>
    /// Proves the output dark, then clears the marker by saving the clean off, answering whether a save that was owed
    /// held; one that fails leaves the marker set.
    /// </summary>
    private async Task<bool> SwitchOffAsync(List<ProtectionNote> notes, CancellationToken cancellationToken)
    {
        await RunAsync(() => _switch.EstablishOffAsync(cancellationToken));
        var history = _state.History;
        var clearing = _hardware.Limits.ClearingCelsius;
        return history is not { MayBeOn: true } ||
               _state.SaveProtecting(history.SwitchedOff(_monitor.LastBoardCelsius, clearing), notes);
    }

    /// <summary>Runs work under the driver's one turn, and delivers its notes once the turn is let go.</summary>
    /// <remarks>
    /// Execute Around: every operation of the lights passes the callers' gate, waits for the same turn and sends its
    /// notes only after letting both go, so a journal that throws can never hold the turn; written once here, no
    /// operation can forget any of it.
    /// </remarks>
    private async Task<T> InTurnAsync<T>(Func<List<ProtectionNote>, Task<T>> work, CancellationToken cancellationToken)
    {
        var notes = new List<ProtectionNote>();
        await _callers.WaitAsync(cancellationToken);
        try
        {
            await _turn.WaitAsync(cancellationToken);

            // The turn is let go before the gate, so a pass waiting for it is its only other waiter.
            try
            {
                return await work(notes);
            }
            finally
            {
                _turn.Release();
            }
        }
        finally
        {
            _callers.Release();
            Deliver(notes);
        }
    }

    /// <summary>Runs work that answers nothing under the driver's one turn.</summary>
    private Task InTurnAsync(Func<List<ProtectionNote>, Task> work, CancellationToken cancellationToken) =>
        InTurnAsync(async notes =>
        {
            await work(notes);
            return true;
        }, cancellationToken);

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
}
