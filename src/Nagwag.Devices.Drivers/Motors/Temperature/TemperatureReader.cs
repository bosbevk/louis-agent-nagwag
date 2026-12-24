using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;

namespace Nagwag.Devices.Drivers.Motors.Temperature;

/// <summary>
/// Reads how warm both motors are, round after round, and says what stands against each. A motor nobody has a fresh
/// answer for counts as one that can't be read, never as cool.
/// </summary>
/// <remarks>
/// Active Object with a latest-value mailbox. A probe takes far longer than a pass of the head's loop, so it is read on
/// a task of its own, and a pass only looks at what was last kept. A slow or silent probe never holds up the loop.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class TemperatureReader(
    ITemperatureProbe panProbe,
    ITemperatureProbe tiltProbe,
    HeadLimits limits,
    TimeProvider clock)
{
    private volatile TemperatureSample? _latest;
    private Task _lastRead = Task.CompletedTask;
    private int _roundsEnded;
    private Task<bool>? _nextTick;

    // Set before the head's loop, which asks for it, begins.
    private long? _beganAt;

    /// <summary>
    /// How many rounds have ended, those that got no answer included. Nothing in the driver asks: the tests do, since
    /// a round has no pass to end with.
    /// </summary>
    public int RoundsEnded => Volatile.Read(ref _roundsEnded);

    /// <summary>
    /// Whether no round is under way or due, or the reader was stopped, with no read still out. Nothing in the driver
    /// asks: the tests do.
    /// </summary>
    public bool IsAtRest =>
        Volatile.Read(ref _nextTick) is { IsCompleted: false } or { IsCanceled: true } && _lastRead.IsCompleted;

    /// <summary>Why each motor may not be used for its warmth now, or none for a motor that is cool.</summary>
    public WarmthPair Judge()
    {
        if (_latest is { } sample)
            return clock.GetElapsedTime(sample.StartedAt) <= limits.SampleStaleAge
                ? new WarmthPair(ReasonAgainst(sample.Pan), ReasonAgainst(sample.Tilt))
                : WarmthPair.Unread;

        // The first answer is late from the moment the head's start would give up on it.
        bool isLate = _beganAt is { } beganAt && clock.GetElapsedTime(beganAt) >= limits.SampleStaleAge;
        return isLate ? WarmthPair.Unread : WarmthPair.Awaited;
    }

    /// <summary>
    /// Reads both probes now and then once a period, until the token is cancelled. It ends only once the last read has
    /// come back, so whoever waits for it hears of one that never does.
    /// </summary>
    public async Task RunAsync(CancellationToken stopping)
    {
        _beganAt = clock.GetTimestamp();
        using var timer = new PeriodicTimer(limits.SampleReadPeriod, clock);
        do
        {
            await ReadBothAsync(stopping);
            Interlocked.Increment(ref _roundsEnded);
        } while (await WaitForTheNextRoundAsync(timer, stopping));

        await _lastRead;
    }

    /// <summary>What this reading says against its motor, or none when the motor is cool.</summary>
    private PartReason? ReasonAgainst(TemperatureReading reading) => reading switch
    {
        { Celsius: { } celsius } when celsius < limits.TooWarmCelsius => null,
        { Celsius: not null } => PartReason.Overheated,
        { Fault: TemperatureFault.ProbeMissing or TemperatureFault.LineDead } => PartReason.NoResponse,
        _ => PartReason.BadReadings
    };

    /// <summary>
    /// Reads one probe and then the other, and keeps what they said once both have answered in time. Otherwise the
    /// round before it stays and grows old, with only what the first one said against its motor added.
    /// </summary>
    private async Task ReadBothAsync(CancellationToken stopping)
    {
        // Both probes may hang on one wire, so no read is started beside one that hasn't come back.
        if (!_lastRead.IsCompleted) return;

        try
        {
            long startedAt = clock.GetTimestamp();
            var pan = await ReadAsync(panProbe, stopping);

            // Bad news waits for nobody: the other probe may never answer. The sample keeps its older start, so nothing
            // in it counts for longer, and only a whole round can say that a motor is cool.
            if (ReasonAgainst(pan) is not null && _latest is { } before) _latest = before with { Pan = pan };

            var tilt = await ReadAsync(tiltProbe, stopping);
            _latest = new TemperatureSample(pan, tilt, startedAt);
        }
        catch (Exception)
        {
            // Too late, given up on, or thrown by a probe that shouldn't: no answer, whichever it was.
        }
    }

    /// <summary>Reads one probe on a thread of its own, and walks away from it at the deadline or the stop.</summary>
    private async Task<TemperatureReading> ReadAsync(ITemperatureProbe probe, CancellationToken stopping)
    {
        // Counted from before the read, however long it takes to get a thread.
        using var deadline = new CancellationTokenSource(limits.SampleReadDeadline, clock);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(stopping, deadline.Token);

        var token = ending.Token;
        var read = Task.Run(() => probe.ReadAsync(token), CancellationToken.None);
        _lastRead = SeeTheEndOfAsync(read);
        return await read.WaitAsync(token);
    }

    /// <summary>Waits for the read to end, however it ends, long after it was given up on if need be.</summary>
    private static async Task SeeTheEndOfAsync(Task read) =>
        await read.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

    /// <summary>Waits for the period to end, and says no when the stop came instead.</summary>
    private async Task<bool> WaitForTheNextRoundAsync(PeriodicTimer timer, CancellationToken stopping)
    {
        try
        {
            var nextTick = timer.WaitForNextTickAsync(stopping).AsTask();
            Volatile.Write(ref _nextTick, nextTick);
            return await nextTick;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
