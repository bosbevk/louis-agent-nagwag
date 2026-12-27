using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.InfraredLights.Protection;
using Nagwag.Devices.Drivers.InfraredLights.Time;

namespace Nagwag.Devices.Drivers.InfraredLights.Loop;

/// <summary>
/// Keeps watch over the lights' hardware from qualification on: it reads it each period in the safety loop, stamps and
/// keeps each pass that reads what protection needs, and calls monitoring lost when a read fails, hangs or goes stale.
/// </summary>
internal sealed class LightsMonitor : IAsyncDisposable
{
    private readonly ILightsHardware _hardware;
    private readonly ProtectionState _state;
    private readonly InhibitLatch _inhibit;
    private readonly SemaphoreSlim _turn;
    private readonly TimeProvider _time;
    private readonly Action<List<ProtectionNote>> _deliver;
    private readonly Func<LightsReading, RunningTime, List<ProtectionNote>, CancellationToken, Task> _inspect;
    private readonly LoopWatchdog _watchdog;
    private readonly SafetyLoop _loop;
    private volatile TrustedPass? _latest;
    private Task? _hanging;

    /// <summary>
    /// A monitor over this hardware, taking the driver's turn for each pass and handing each trusted reading to the
    /// protection.
    /// </summary>
    public LightsMonitor(ILightsHardware hardware, ProtectionState state, InhibitLatch inhibit, SemaphoreSlim turn,
        TimeProvider time, Action<List<ProtectionNote>> deliver,
        Func<LightsReading, RunningTime, List<ProtectionNote>, CancellationToken, Task> inspect)
    {
        _hardware = hardware;
        _state = state;
        _inhibit = inhibit;
        _turn = turn;
        _time = time;
        _deliver = deliver;
        _inspect = inspect;
        _watchdog = new LoopWatchdog(time, hardware.Limits.StaleAge, () => _loop!.HasEnded, Lose);
        _loop = new SafetyLoop(time, hardware.Limits.SamplingPeriod, hardware.Limits.ReadDeadline, PassAsync);
    }

    /// <summary>How long the loop has watched the lights.</summary>
    public RunningTime RunningTime { get; private set; }

    /// <summary>The board's temperature at the last pass the loop trusted.</summary>
    public Measurement LastBoardCelsius => _latest?.Sample.Reading.BoardCelsius ?? Measurement.NotMeasured;

    /// <summary>Whether the last pass is recent enough to trust, now.</summary>
    public bool IsFresh => _watchdog.IsFresh;

    /// <summary>
    /// The first reading, under the caller's turn: hardware that doesn't answer, or never measures the temperature,
    /// can't qualify, and one that doesn't measure the current qualifies with the lights showing it.
    /// </summary>
    public async Task<LightsReading> ReadFirstAsync(List<ProtectionNote> notes, CancellationToken cancellationToken)
    {
        var readAt = _time.GetTimestamp();
        var readAtUtc = _time.GetUtcNow();
        var reading = await ReadAsync(cancellationToken) ??
                      throw new PartFailedException(DevicePart.InfraredLights, PartReason.NoResponse);
        if (!reading.BoardCelsius.IsMeasured)
            throw new PartFailedException(DevicePart.InfraredLights, PartReason.BadReadings);

        Stamp(reading, readAt, readAtUtc);
        Keep(reading, notes);
        return reading;
    }

    /// <summary>
    /// The last pass the loop trusted, from memory, taking no turn and asking no hardware; no response unless the
    /// driver is qualified and not stopped, the loop still runs and the pass is no older than the stale age.
    /// </summary>
    public LightsSample ReadLatest()
    {
        _state.ThrowUnlessReadMayGoAhead();

        // The pass is read once, so its sample and its stamp always belong together.
        var latest = _latest;
        if (latest is null || !_loop.IsRunning ||
            _time.GetElapsedTime(latest.ReadAt) > _hardware.Limits.StaleAge)
            throw new PartFailedException(DevicePart.InfraredLights, PartReason.NoResponse);
        return latest.Sample;
    }

    /// <summary>Carries on the running time the history kept, so a restart keeps every trip in its window.</summary>
    public void Resume(RunningTime saved) => RunningTime = saved;

    /// <summary>Starts the loop and its watchdog.</summary>
    public void Start()
    {
        _watchdog.Start(_hardware.Limits.SamplingPeriod);
        _loop.Start();
    }

    /// <summary>Stops the watchdog first, so the loop's end isn't taken for a loss, then the loop.</summary>
    public async ValueTask DisposeAsync()
    {
        _watchdog.Dispose();
        await _loop.DisposeAsync();
    }

    /// <summary>
    /// One pass: an owed inhibit asserted again, then a read within its deadline, under the driver's turn, stamped if
    /// it can be trusted.
    /// </summary>
    private async Task PassAsync(CancellationToken cancellationToken)
    {
        var notes = new List<ProtectionNote>();
        await _turn.WaitAsync(cancellationToken);
        try
        {
            _inhibit.RetryIfOwed(notes);

            // Stamped as of when the read began: never later than what it read, and the same however long it took. The
            // steady clock is used, so a wall clock set back or forward changes no stamp's age.
            var readAt = _time.GetTimestamp();
            var readAtUtc = _time.GetUtcNow();
            var reading = await ReadAsync(cancellationToken);
            if (reading is null || !IsEnoughForProtection(reading))
            {
                LoseMonitoring(notes);
                return;
            }

            Stamp(reading, readAt, readAtUtc);
            Keep(reading, notes);
            await _inspect(reading, RunningTime, notes, cancellationToken);
        }
        finally
        {
            _turn.Release();
            _deliver(notes);
        }
    }

    /// <summary>
    /// Reads the hardware within its deadline; a read that fails or hangs answers nothing, and while one walked away
    /// from still hangs no other is started, so reads never pile up on hardware that doesn't answer.
    /// </summary>
    private async Task<LightsReading?> ReadAsync(CancellationToken cancellationToken)
    {
        if (_hanging is { IsCompleted: false })
            return null;

        var reading = _hardware.ReadAsync(cancellationToken);
        try
        {
            return await reading.WaitAsync(_hardware.Limits.ReadDeadline, _time, cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            _hanging = reading;
            return null;
        }
    }

    /// <summary>The temperature always, and the current too whenever the lights may be on.</summary>
    private bool IsEnoughForProtection(LightsReading reading) =>
        reading.BoardCelsius.IsMeasured && (reading.CurrentAmps.IsMeasured || !_state.MayBeOn);

    /// <summary>
    /// Takes a reading the driver keeps, at qualification or on a pass, as monitoring back, and decides from it alone
    /// whether the current is unmeasured, noted once as it becomes so.
    /// </summary>
    private void Keep(LightsReading reading, List<ProtectionNote> notes)
    {
        if (_state.MarkMonitored(reading.CurrentAmps.IsMeasured))
            notes.Add(new ProtectionNote(ProtectionCause.CurrentUnmeasured));
    }

    /// <summary>
    /// Marks a pass completed, as of when its read began, keeps it as the latest trusted pass, and adds what the loop
    /// watched to the running time.
    /// </summary>
    private void Stamp(LightsReading reading, long readAt, DateTimeOffset readAtUtc)
    {
        if (_latest is { } last)
            RunningTime = RunningTime.After(_time.GetElapsedTime(last.ReadAt, readAt), _hardware.Limits.SamplingPeriod);
        _latest = new TrustedPass(new LightsSample(reading, readAtUtc), readAt);
        _watchdog.Stamp(readAt);
    }

    /// <summary>The watchdog's call: monitoring lost, noted at once, since it holds no turn.</summary>
    private void Lose()
    {
        var notes = new List<ProtectionNote>();
        LoseMonitoring(notes);
        _deliver(notes);
    }

    /// <summary>
    /// Marks monitoring lost, and asserts the inhibit at once while the lights may be on, or while one is still owed
    /// whatever the marker says; never throwing, since the watchdog's timer calls it.
    /// </summary>
    private void LoseMonitoring(List<ProtectionNote> notes)
    {
        if (_state.LoseMonitoring(out var mayBeOn))
            notes.Add(new ProtectionNote(ProtectionCause.MonitoringLost));
        if (mayBeOn)
            _inhibit.TryAssert(notes);
        else
            _inhibit.RetryIfOwed(notes);
    }

    /// <summary>
    /// A pass the loop trusted: what it read with the UTC time, and the steady stamp that tells its age.
    /// </summary>
    private sealed record TrustedPass(LightsSample Sample, long ReadAt);
}
