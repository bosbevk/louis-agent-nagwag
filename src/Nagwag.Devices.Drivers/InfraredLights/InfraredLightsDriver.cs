using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.History;
using Nagwag.Devices.Drivers.InfraredLights.Notes;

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
    private static readonly PartHealth NotQualified =
        new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.NoResponse);

    private readonly SemaphoreSlim _turn = new(1, 1);
    private readonly ILightsHardware _hardware;
    private readonly HistoryStore _store;
    private readonly IProtectionJournal _journal;
    private readonly TimeProvider _time;
    private ProtectionHistory? _history;
    private ProtectionCause? _lockout;
    private PartFailedException? _fault;
    private volatile bool _qualified;
    private volatile PartHealth _health = NotQualified;

    /// <summary>A driver over this hardware, keeping its history here, noting what it does to this journal.</summary>
    public InfraredLightsDriver(
        ILightsHardware hardware, HistoryLocation location, IProtectionJournal journal, TimeProvider time)
    {
        _hardware = hardware;
        _store = new HistoryStore(location);
        _journal = journal;
        _time = time;
    }

    /// <summary>Whether qualification finished in time, so the driver may act on what it read.</summary>
    public bool IsQualified => _qualified;

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>([_health]);

    /// <inheritdoc />
    public async Task QualifyAsync(CancellationToken cancellationToken)
    {
        var notes = new List<ProtectionNote>();
        await _turn.WaitAsync(cancellationToken);
        try
        {
            await RunAsync(() => EstablishOffAsync(cancellationToken));
            ReadHistory(notes);

            // A start the caller gave up on counts for nothing, however well it went.
            cancellationToken.ThrowIfCancellationRequested();
            _qualified = true;
            Publish();
        }
        finally
        {
            _turn.Release();
            Deliver(notes);
        }
    }

    /// <inheritdoc />
    public Task TurnOnAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    /// <inheritdoc />
    public Task TurnOffAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    /// <inheritdoc />
    public void AssertInhibit() => _hardware.AssertInhibit();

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

            await EstablishOffAsync(cancellationToken);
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

    /// <summary>Lets the driver go; nothing it holds outlives it.</summary>
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>Reads the history a start may trust, and holds the lockout it finds or its failure means.</summary>
    private void ReadHistory(List<ProtectionNote> notes)
    {
        if (!_store.TryReadTrusted(out var history, out var failure))
        {
            LockOut(failure, notes);
            return;
        }

        _history = history;
        if (history.Lockout is { } held)
            LockOut(held, notes);
    }

    /// <summary>Holds the lights locked out for this cause, and notes it.</summary>
    private void LockOut(ProtectionCause cause, List<ProtectionNote> notes, Exception? failure = null)
    {
        _lockout = cause;
        notes.Add(new ProtectionNote(cause, failure));
        Publish();
    }

    /// <summary>Switches the output off and proves it dark by reading it back.</summary>
    private async Task EstablishOffAsync(CancellationToken cancellationToken)
    {
        LightsOutput output;
        try
        {
            await _hardware.SwitchAsync(LightsOutput.Off, cancellationToken);
            output = await _hardware.ReadOutputAsync(cancellationToken);
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            throw new PartFailedException(DevicePart.InfraredLights, PartReason.NoResponse);
        }

        if (output != LightsOutput.Off)
            throw new PartFailedException(DevicePart.InfraredLights, PartReason.HardwareFault);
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
            _fault = failed;
            Publish();
            throw;
        }
    }

    /// <summary>Works out the lights' health from what the driver holds, for the check to answer at once.</summary>
    private void Publish() =>
        _health = (_lockout, _fault, _qualified) switch
        {
            ({ }, _, _) => Unavailable(PartReason.ProtectionLockout),
            (_, { } fault, _) => Unavailable(fault.Reason),
            (_, _, false) => NotQualified,
            _ => PartHealth.Ok(DevicePart.InfraredLights)
        };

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

    /// <summary>The lights unavailable, for this reason.</summary>
    private static PartHealth Unavailable(PartReason reason) =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, reason);

    /// <summary>A failure of the hardware or the disk, which protection answers, not a mistake in the code.</summary>
    private static bool IsHardwareOrDisk(Exception failure) =>
        failure is IOException or PartFailedException or PlatformNotSupportedException or UnauthorizedAccessException;
}
