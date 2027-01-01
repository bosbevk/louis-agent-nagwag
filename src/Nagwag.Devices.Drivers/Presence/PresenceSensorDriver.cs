using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.HeatSensor;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Presence.Radar;
using Nagwag.Devices.Drivers.Presence.Radar.Loop;

namespace Nagwag.Devices.Drivers.Presence;

/// <summary>
/// The eye's radar and heat sensor, watched all the time by the driver's own loops, so a read or a health check
/// answers from memory at once, and a part that turns faulty is thrown once, at the first read after, and not again
/// until a health check has shown it ok.
/// </summary>
/// <remarks>
/// Ports and Adapters: the watching is written once here, over <see cref="ISensorLine"/> and
/// <see cref="IRadarSerialPort"/>, so the pretend lines and radar and the real ones run the very same code. The loops
/// run on the driver's own stop token, never a caller's, so a caller that gives up never stops the watching.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class PresenceSensorDriver : IPresenceSensor, IQualifies, IStops, IAsyncDisposable
{
    // The radar judges its own line's failed reads, and its health turns only once they last.
    private const int NoSpells = 0;

    private readonly Lock _gate = new();
    private readonly CancellationTokenSource _stopping = new();
    private readonly PartOnset _radarOnset = new();
    private readonly PartOnset _heatOnset = new();
    private readonly PresenceNotes _notes;
    private readonly HeatSensorWatch _heat;
    private readonly RadarWatch _radar;
    private readonly LinesLoop _lines;
    private readonly RadarReaderLoop _reader;
    private readonly PresenceLimits _limits;
    private readonly TimeProvider _time;
    private Task _running = Task.CompletedTask;
    private bool _started;
    private bool _stopped;

    /// <summary>A driver over these lines and this port, within these limits, noting what it finds.</summary>
    public PresenceSensorDriver(ISensorLine pirLine, ISensorLine radarOutLine, IRadarSerialPort radarPort,
        PresenceLimits limits, IPresenceJournal journal, TimeProvider time)
    {
        // From here on nobody can reach the program's own journal, so no loop made below can ever wait for it.
        _notes = new PresenceNotes(journal);
        journal = _notes;

        _limits = limits;
        _time = time;
        _heat = new HeatSensorWatch(limits, time);
        _radar = new RadarWatch(limits, time);
        _lines = new LinesLoop(pirLine, radarOutLine, _heat, _radar, limits, journal, time);
        _reader = new RadarReaderLoop(radarPort, _radar, limits, journal, time);
    }

    /// <summary>Its radar reaches 5 metres, the farthest Hi-Link declares the LD2410C senses.</summary>
    /// <seealso href="https://www.hlktech.net/index.php?id=1095">Hi-Link, the HLK-LD2410C's page: the farthest sensing distance can reach 5 meters</seealso>
    public double RadarReachMetres => 5.0;

    /// <summary>Ends once the journal has been given every note made so far.</summary>
    internal Task NotesWritten => _notes.AllWritten;

    /// <summary>
    /// Begins the watching, then waits a moment for both lines' first read; a part that fails or hangs here shows in
    /// its health, never as a failed start. A start that was called off ends as a cancellation, and the watching goes
    /// on until the stop.
    /// </summary>
    public async Task QualifyAsync(CancellationToken cancellationToken)
    {
        // The wait is over once a line that wasn't read would be stale anyway, so a longer one could tell nobody more.
        // It ends without a word then, since the sensor's own health says that its line never answered.
        if (StartTheLoops())
            await _lines.FirstReads.WaitAsync(_limits.HeatLineStaleAge, _time, cancellationToken)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        // Asked last, so a start that got its thread too late has begun the watching all the same.
        cancellationToken.ThrowIfCancellationRequested();
    }

    /// <inheritdoc />
    public Task<PresenceReading> ReadAsync(CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<PresenceReading>(cancellationToken);

        var now = _time.GetTimestamp();
        if (TakeOnset(now) is { } onset) return Task.FromException<PresenceReading>(onset);

        // Counted before the reading, so a movement in between is told with the next one, and never as a count that
        // this reading still says no to.
        var movements = _heat.Movements;
        // Both halves answer, a faulted one too: the service leaves out whichever its health says not to trust.
        var reading = new PresenceReading(_radar.Reading(now), _heat.Reading(now)) { HeatMovements = movements };
        return Task.FromResult(reading);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<IReadOnlyList<PartHealth>>(cancellationToken);

        return Task.FromResult(TakeHealth());
    }

    /// <summary>
    /// Ends every loop and closes the radar's link, and walks away when the caller's token ends, as a cancellation,
    /// even from a line that hangs or a link that hangs on its close. A second stop does nothing more.
    /// </summary>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        var running = await SignalTheStopAsync();
        await running.WaitAsync(cancellationToken);
    }

    /// <summary>Signals the loops to end, without waiting on a link that may hang.</summary>
    public async ValueTask DisposeAsync() => await SignalTheStopAsync();

    /// <summary>
    /// Marks the driver stopped and, at the first stop, cancels the loops' token; gives the loops to wait for.
    /// </summary>
    private async Task<Task> SignalTheStopAsync()
    {
        var (running, first) = TakeTheStop();
        if (!first) return running;

        await _stopping.CancelAsync();

        // The source goes once the loops that hold its token have ended, never under them; a hung one keeps it.
        _ = running.ContinueWith(_ => _stopping.Dispose(), CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        return running;
    }

    /// <summary>
    /// Starts every loop on the driver's stop token, and answers whether this call did: never a second time, nor after
    /// a stop.
    /// </summary>
    private bool StartTheLoops()
    {
        lock (_gate)
        {
            if (_started || _stopped) return false;

            // Each loop begins on a thread of its own, so nothing here waits for a line or a link. A read that hung
            // under this lock would hold every health check and every reading with it.
            var stopping = _stopping.Token;
            _started = true;
            _running = Task.WhenAll(_lines.RunAsync(stopping), Task.Run(() => _reader.RunAsync(stopping)));
            return true;
        }
    }

    /// <summary>
    /// Marks the driver stopped, so nothing starts after, and gives the loops to wait for and whether this was the
    /// first stop.
    /// </summary>
    private (Task Running, bool First) TakeTheStop()
    {
        lock (_gate)
        {
            var first = !_stopped;
            _stopped = true;
            return (_running, first);
        }
    }

    /// <summary>
    /// Both parts' health for a check. The service trusts a part the check shows ok from then on, so its next fault is
    /// thrown even when no read has run since.
    /// </summary>
    private IReadOnlyList<PartHealth> TakeHealth()
    {
        lock (_gate)
        {
            // Counted before the look, so a line read that fails during it is still thrown later, never forgotten.
            var failedSpells = _heat.FailedSpells;
            var now = _time.GetTimestamp();
            var radar = _radar.Report(now);
            var heat = _heat.Report(now);

            _radarOnset.TakeCheck(radar, NoSpells);
            _heatOnset.TakeCheck(heat, failedSpells);
            return [radar, heat];
        }
    }

    /// <summary>
    /// The failure of a part that has turned faulty since it was last seen ok, given once to whichever read comes
    /// first; none when no part has. Looking never counts as a health check showing the fault.
    /// </summary>
    private PartFailedException? TakeOnset(long now)
    {
        lock (_gate)
        {
            // Counted before the look here too. A second part that turned faulty keeps its onset for the next read.
            var failedSpells = _heat.FailedSpells;
            return _radarOnset.TakeFor(_radar.HealthAt(now), NoSpells)
                ?? _heatOnset.TakeFor(_heat.HealthAt(now), failedSpells);
        }
    }
}
