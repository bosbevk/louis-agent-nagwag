using LouisAgent.Choices;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Vitals;

/// <summary>
/// Follows the Pi's own heat and memory for as long as a bench run lasts, and writes them down minute by minute beside
/// the cases' rows.
/// </summary>
public sealed class PiVitalsSampler : IDisposable
{
    /// <summary>What every row of the Pi's vitals is filed under.</summary>
    private const string CaseId = "pi-vitals";

    /// <summary>What readings are counted in.</summary>
    private const string Count = "count";

    /// <summary>How often the temperature is read.</summary>
    private static readonly TimeSpan Period = TimeSpan.FromSeconds(5);

    /// <summary>How long a reading may be early or late and still be the one that was due.</summary>
    private static readonly TimeSpan HalfAPeriod = Period / 2;

    private readonly Func<decimal?> _readTemperature;
    private readonly Func<IReadOnlyList<PiVitalsReader.Reading>> _readMemory;
    private readonly Action<MeasurementRow> _append;
    private readonly TimeProvider _clock;
    private readonly CancellationTokenSource _stopping = new();
    private Task _loop = Task.CompletedTask;

    // What follows belongs to the start until it makes the loop, and to the loop from then on.
    private readonly SortedDictionary<int, MinuteTally> _unwritten = [];
    private long _startedAt;
    private TimeSpan? _lastCounted;
    private int _lastMemoryMinute = -1;
    private int _calledForInAll;
    private int _readInAll;

    /// <summary>A sampler that reads the Pi through this reader, and writes to the run's own file.</summary>
    public PiVitalsSampler(PiVitalsReader reader, BenchMeasurements measurements, TimeProvider clock)
        : this(reader.ReadTemperature, reader.ReadMemory, measurements.Append, clock)
    {
    }

    /// <summary>A sampler that is told how to read the Pi, and what to do with a row.</summary>
    internal PiVitalsSampler(
        Func<decimal?> readTemperature,
        Func<IReadOnlyList<PiVitalsReader.Reading>> readMemory,
        Action<MeasurementRow> append,
        TimeProvider clock)
    {
        _readTemperature = readTemperature;
        _readMemory = readMemory;
        _append = append;
        _clock = clock;
    }

    /// <summary>
    /// Takes the first reading now, and one every five seconds from then on. If the first one can't be taken or kept it
    /// throws why, and no other follows.
    /// </summary>
    public void Start()
    {
        _startedAt = _clock.GetTimestamp();
        TakeAReading();

        // The timer is made here, so the next reading's time counts from now and not from when the loop gets going.
        var timer = new PeriodicTimer(Period, _clock);
        _loop = Task.Run(() => RunAsync(timer, _stopping.Token));
    }

    /// <summary>
    /// Ends the readings and writes down what they came to, with a last row that says the vitals ended. If a row
    /// couldn't be kept, it throws what the writer said.
    /// </summary>
    public async Task StopAsync()
    {
        await _stopping.CancelAsync();
        await _loop;
    }

    /// <summary>Lets go of the stop's signal, once the sampler has stopped.</summary>
    public void Dispose() => _stopping.Dispose();

    /// <summary>How many readings were missed when the next one comes this long after the last.</summary>
    // A reading is missed once the next one is more than half a period past its time. The one tick taken off keeps a
    // reading that is late by exactly that half from counting as missed.
    internal static int CountMissed(TimeSpan sinceLast) =>
        (int)((sinceLast - HalfAPeriod - TimeSpan.FromTicks(1)).Ticks / Period.Ticks);

    /// <summary>Whether a reading this long after the last counted one is a reading of its own.</summary>
    // After a stall the timer ticks again at once, and that extra reading was never called for.
    internal static bool IsCounted(TimeSpan sinceLast) => sinceLast >= HalfAPeriod;

    /// <summary>Reads and writes until it is stopped, or until a row can't be kept.</summary>
    private async Task RunAsync(PeriodicTimer timer, CancellationToken stopping)
    {
        using (timer)
        {
            while (await WaitForTheNextTickAsync(timer, stopping)) TakeAReading();
        }

        WriteTheEnd(_clock.GetElapsedTime(_startedAt), _clock.GetUtcNow());
    }

    /// <summary>
    /// Writes the last minute's heat, the memory as it stands now, and at the very end that the vitals ended.
    /// </summary>
    private void WriteTheEnd(TimeSpan now, DateTimeOffset utc)
    {
        CloseMinutesBefore(now, utc);
        foreach (var (minute, tally) in _unwritten) Write(minute, tally, utc);
        WriteMemory(MinuteOf(now), utc);

        // This row says that all before it was kept, so it is only reached when nothing failed.
        Write(Row(MinuteOf(now), utc, VitalsInstrument.Ended.Wire(), Count) with
        {
            Expected = _calledForInAll,
            Observed = _readInAll
        });
    }

    /// <summary>
    /// Reads the temperature, writes what this reading settles, and once a minute reads the memory too.
    /// </summary>
    private void TakeAReading()
    {
        // The time is taken before the Pi is read, so a read that takes long doesn't pass for one that came late.
        var now = _clock.GetElapsedTime(_startedAt);
        var utc = _clock.GetUtcNow();
        decimal? temperature = _readTemperature();

        // One that comes too soon isn't counted, but what it saw is still heat.
        if (temperature is not null) TallyOf(now).NoteHeat(temperature.Value);
        if (_lastCounted is { } last && !IsCounted(now - last)) return;

        CloseMinutesBefore(now, utc);
        TallyOf(now).CountReading(temperature is not null);
        _lastCounted = now;
        WriteMemoryOnceAMinute(MinuteOf(now), utc);
    }

    /// <summary>
    /// Charges each reading missed up to now to the minute it was due in, then writes the minutes that are over and the
    /// gap itself.
    /// </summary>
    private void CloseMinutesBefore(TimeSpan now, DateTimeOffset utc)
    {
        // Misses are counted from the clock, since the timer makes one tick of all it slept through.
        int missed = _lastCounted is { } last ? CountMissed(now - last) : 0;
        for (int due = 1; due <= missed; due++) TallyOf(_lastCounted!.Value + due * Period).CountMiss();

        foreach (int minute in _unwritten.Keys.Where(minute => minute < MinuteOf(now)).ToList())
        {
            Write(minute, _unwritten[minute], utc);
            _unwritten.Remove(minute);
        }

        if (missed > 0)
            Write(Row(MinuteOf(now), utc, VitalsInstrument.TemperatureGap.Wire(), Count) with { Observed = missed });
    }

    /// <summary>
    /// Writes how warm a minute got and how many of its readings were taken, and adds those to the run's.
    /// </summary>
    private void Write(int minute, MinuteTally tally, DateTimeOffset utc)
    {
        _calledForInAll += tally.CalledFor;
        _readInAll += tally.Read;

        Write(Row(minute, utc, VitalsInstrument.CpuTemperature.Wire(), "millidegrees Celsius") with
        {
            Observed = tally.Highest
        });
        Write(Row(minute, utc, VitalsInstrument.TemperatureReadings.Wire(), Count) with
        {
            Expected = tally.CalledFor,
            Observed = tally.Read
        });
    }

    /// <summary>Reads the memory and writes it down, the first time it is asked in a minute.</summary>
    private void WriteMemoryOnceAMinute(int minute, DateTimeOffset utc)
    {
        if (minute == _lastMemoryMinute) return;

        _lastMemoryMinute = minute;
        WriteMemory(minute, utc);
    }

    /// <summary>Reads the memory now, and writes it down under this minute.</summary>
    private void WriteMemory(int minute, DateTimeOffset utc)
    {
        foreach (var reading in _readMemory())
            Write(Row(minute, utc, reading.Name, reading.Unit) with { Observed = reading.Value });
    }

    /// <summary>Hands a row to the run's writer.</summary>
    private void Write(MeasurementRow row) => _append(row);

    /// <summary>A row of the Pi's vitals under this minute's number, with nothing in it yet.</summary>
    private static MeasurementRow Row(int minute, DateTimeOffset utc, string instrument, string unit) =>
        new(CaseId, minute, utc, instrument, unit);

    /// <summary>The number of the minute this time falls in, from 0 at the first reading.</summary>
    // A minute starts half a period before its first reading is due, where no tick falls. So one that comes a touch
    // early, or late after a miss, still counts in the minute it was due in.
    private static int MinuteOf(TimeSpan time) => (int)(time + HalfAPeriod).TotalMinutes;

    /// <summary>What is known so far of the minute this time falls in.</summary>
    private MinuteTally TallyOf(TimeSpan time)
    {
        int minute = MinuteOf(time);
        if (!_unwritten.TryGetValue(minute, out var tally)) _unwritten[minute] = tally = new MinuteTally();

        return tally;
    }

    /// <summary>Waits for the next tick, and says no when the stop came instead.</summary>
    private static async Task<bool> WaitForTheNextTickAsync(PeriodicTimer timer, CancellationToken stopping)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stopping);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    /// <summary>One minute's highest temperature, and its readings called for and taken, as they add up.</summary>
    private sealed class MinuteTally
    {
        /// <summary>The highest temperature seen, or none.</summary>
        public decimal? Highest { get; private set; }

        /// <summary>The readings the minute called for, those missed too.</summary>
        public int CalledFor { get; private set; }

        /// <summary>The readings that gave a temperature.</summary>
        public int Read { get; private set; }

        /// <summary>Keeps this temperature if it is the highest yet.</summary>
        public void NoteHeat(decimal temperature) => Highest = Math.Max(temperature, Highest ?? temperature);

        /// <summary>Counts a reading that was taken, whether or not it gave a temperature.</summary>
        public void CountReading(bool hasTemperature)
        {
            CalledFor++;
            if (hasTemperature) Read++;
        }

        /// <summary>Counts a reading that never came.</summary>
        public void CountMiss() => CalledFor++;
    }
}
