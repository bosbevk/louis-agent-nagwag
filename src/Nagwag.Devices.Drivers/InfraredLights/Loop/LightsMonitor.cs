using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.Notes;

namespace Nagwag.Devices.Drivers.InfraredLights.Loop;

/// <summary>
/// Keeps watch over the lights' hardware from qualification on: it reads it each period in the safety loop, stamps
/// each pass that reads what protection needs, and calls monitoring lost when a read fails, hangs or goes stale.
/// </summary>
internal sealed class LightsMonitor : IAsyncDisposable
{
    private readonly ILightsHardware _hardware;
    private readonly ProtectionState _state;
    private readonly SemaphoreSlim _turn;
    private readonly TimeProvider _time;
    private readonly Action<List<ProtectionNote>> _deliver;
    private readonly Func<LightsReading, RunningTime, List<ProtectionNote>, CancellationToken, Task> _inspect;
    private readonly LoopWatchdog _watchdog;
    private readonly SafetyLoop _loop;
    private long? _lastPass;
    private Task? _hanging;
    private int _inhibitFailing;

    /// <summary>
    /// A monitor over this hardware, taking the driver's turn for each pass and handing each trusted reading to the
    /// protection.
    /// </summary>
    public LightsMonitor(ILightsHardware hardware, ProtectionState state, SemaphoreSlim turn, TimeProvider time,
        Action<List<ProtectionNote>> deliver,
        Func<LightsReading, RunningTime, List<ProtectionNote>, CancellationToken, Task> inspect)
    {
        _hardware = hardware;
        _state = state;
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
    public Measurement LastBoardCelsius { get; private set; } = Measurement.NotMeasured;

    /// <summary>Whether the last pass is recent enough to trust, now.</summary>
    public bool IsFresh => _watchdog.IsFresh;

    /// <summary>
    /// The first reading, under the caller's turn: hardware that doesn't answer, or never measures the temperature,
    /// can't qualify.
    /// </summary>
    public async Task<LightsReading> ReadFirstAsync(CancellationToken cancellationToken)
    {
        var readAt = _time.GetTimestamp();
        var reading = await ReadAsync(cancellationToken) ??
                      throw new PartFailedException(DevicePart.InfraredLights, PartReason.NoResponse);
        if (!reading.BoardCelsius.IsMeasured)
            throw new PartFailedException(DevicePart.InfraredLights, PartReason.BadReadings);

        Stamp(reading, readAt);
        return reading;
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

    /// <summary>One pass: a read within its deadline, under the driver's turn, stamped if it can be trusted.</summary>
    private async Task PassAsync(CancellationToken cancellationToken)
    {
        var notes = new List<ProtectionNote>();
        await _turn.WaitAsync(cancellationToken);
        try
        {
            // Stamped as of when the read began: never later than what it read, and the same however long it took. The
            // steady clock is used, so a wall clock set back or forward changes no stamp's age.
            var readAt = _time.GetTimestamp();
            var reading = await ReadAsync(cancellationToken);
            if (reading is null || !IsEnoughForProtection(reading))
            {
                LoseMonitoring(notes);
                return;
            }

            Stamp(reading, readAt);
            _state.MarkMonitored();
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
    /// Marks a pass completed, as of when its read began, keeps its board reading, and adds what the loop watched to
    /// the running time.
    /// </summary>
    private void Stamp(LightsReading reading, long readAt)
    {
        LastBoardCelsius = reading.BoardCelsius;
        if (_lastPass is { } last)
            RunningTime = RunningTime.After(_time.GetElapsedTime(last, readAt), _hardware.Limits.SamplingPeriod);
        _lastPass = readAt;
        _watchdog.Stamp(readAt);
    }

    /// <summary>The watchdog's call: monitoring lost, noted at once, since it holds no turn.</summary>
    private void Lose()
    {
        var notes = new List<ProtectionNote>();
        LoseMonitoring(notes);
        _deliver(notes);
    }

    /// <summary>Marks monitoring lost, and asserts the inhibit at once while the lights may be on.</summary>
    private void LoseMonitoring(List<ProtectionNote> notes)
    {
        if (_state.LoseMonitoring(out var mayBeOn))
            notes.Add(new ProtectionNote(ProtectionCause.MonitoringLost));
        if (!mayBeOn)
            return;

        _state.MarkInhibited();
        AssertInhibit(notes);
    }

    /// <summary>
    /// Asserts the hardware's inhibit. One that throws holds the lights as a hardware fault and is noted once per run
    /// of failures; the next loss, at the watchdog's next tick, asserts it again.
    /// </summary>
    private void AssertInhibit(List<ProtectionNote> notes)
    {
        try
        {
            _hardware.AssertInhibit();
            Interlocked.Exchange(ref _inhibitFailing, 0);
        }
        catch (Exception)
        {
            // Never out of the watchdog's timer, where it would end the process: on is already refused.
            _state.Keep(new PartFailedException(DevicePart.InfraredLights, PartReason.HardwareFault));
            if (Interlocked.Exchange(ref _inhibitFailing, 1) == 0)
                notes.Add(new ProtectionNote(ProtectionCause.InhibitFailed));
        }
    }
}
