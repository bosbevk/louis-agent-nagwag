using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Vitals;

/// <summary>
/// Each minute of a bench run says how warm the Pi got, how many readings that minute called for and how many it got.
/// So a sampler that slept or died shows as readings missed, never as a cool Pi.
/// </summary>
/// <remarks>
/// The sampler reads once as it starts, so a whole minute holds twelve readings from its first second on. A test moves
/// the clock only once the temperature has been read. The first reading of a minute reads the memory after that, so a
/// test that says when the memory was read waits for its rows too before it moves the clock on.
/// </remarks>
[Category("Integration")]
public sealed class PiVitalsSamplerTests
{
    /// <summary>A Pi at work, in millidegrees Celsius.</summary>
    private const decimal Warm = 48312m;

    /// <summary>What the last row of each look at the memory is called.</summary>
    private const string LastOfTheMemory = "Nagwag.Watched VmRSS";

    /// <summary>How long a step that should end may take on a slow machine: one period of the sampler.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>When each test's sampler takes its first reading.</summary>
    private static readonly DateTimeOffset StartedAt = new(2026, 12, 24, 8, 0, 0, TimeSpan.Zero);

    private readonly ConcurrentDictionary<TimeSpan, TaskCompletionSource> _readings = [];
    private readonly ConcurrentDictionary<DateTimeOffset, TaskCompletionSource> _memoriesKept = [];
    private readonly ConcurrentQueue<MeasurementRow> _rows = [];
    private FakeTimeProvider _clock = new();
    private Func<TimeSpan, decimal?> _temperatureAt = _ => Warm;

    /// <summary>
    /// A clock at the start, on a machine set to South African time, and a Pi whose warmth never moves.
    /// </summary>
    [SetUp]
    public void SetTheClock()
    {
        _clock = new FakeTimeProvider(StartedAt);
        _clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("two ahead", TimeSpan.FromHours(2), null, null));
        _temperatureAt = _ => Warm;
        _readings.Clear();
        _memoriesKept.Clear();
        _rows.Clear();
    }

    /// <summary>
    /// A whole minute called for twelve readings, and a miss is charged to the minute it was due in, not to the one the
    /// gap ended in.
    /// </summary>
    [Test]
    public async Task EachMinute_IsWrittenWithItsReadingsCalledForAndRead()
    {
        using var sampler = await StartAsync();
        await ReadEveryPeriodAsync(until: 110);
        await AdvanceAsync(30);
        await ReadEveryPeriodAsync(until: 175);
        await StopAsync(sampler);

        Assert.Multiple(() =>
        {
            Assert.That(Counts,
                Is.EqualTo(new (int, decimal?, decimal?, decimal?)[]
                {
                    (0, 12, 12, 0), (1, 12, 11, -1), (2, 12, 8, -4)
                }));
            Assert.That(Gaps, Is.EqualTo(new (int, decimal?, DateTimeOffset)[] { (2, 5, After(140)) }));
            Assert.That(-Counts.Sum(minute => minute.Deviation), Is.EqualTo(5), "the misses of the minutes together");
        });
    }

    /// <summary>
    /// A reading is late only past a period and a half, and one that comes within half a period is no reading of its
    /// own.
    /// </summary>
    [TestCase(2.4, 0, false)]
    [TestCase(2.5, 0, true)]
    [TestCase(5.05, 0, true)]
    [TestCase(7.5, 0, true)]
    [TestCase(7.6, 1, true)]
    [TestCase(10, 1, true)]
    [TestCase(12.5, 1, true)]
    [TestCase(20, 3, true)]
    public void TheGapRule_CountsAMissOnlyPastAPeriodAndAHalf(double seconds, int missed, bool isCounted)
    {
        var sinceLast = TimeSpan.FromSeconds(seconds);

        Assert.Multiple(() =>
        {
            Assert.That(PiVitalsSampler.CountMissed(sinceLast), Is.EqualTo(missed), "readings missed");
            Assert.That(PiVitalsSampler.IsCounted(sinceLast), Is.EqualTo(isCounted), "whether it is counted");
        });
    }

    /// <summary>A tick a little late is no gap, and a real one says how many readings it cost.</summary>
    [Test]
    public async Task AGap_IsWrittenWithTheReadingsMissed()
    {
        using var sampler = await StartAsync();
        await AdvanceAsync(5.05);
        await AdvanceAsync(20);
        await StopAsync(sampler);

        Assert.That(Gaps, Is.EqualTo(new (int, decimal?, DateTimeOffset)[] { (0, 3, After(25.05)) }));
    }

    /// <summary>A run that ends partway through a minute still says how warm that part got.</summary>
    [Test]
    public async Task TheLastPartMinute_IsWrittenAtTheStop()
    {
        _temperatureAt = at => at == TimeSpan.FromSeconds(10) ? 51000m : Warm;
        using var sampler = await StartAsync();
        await ReadEveryPeriodAsync(until: 20);
        _clock.Advance(TimeSpan.FromSeconds(2));
        await StopAsync(sampler);

        Assert.Multiple(() =>
        {
            Assert.That(Highest, Is.EqualTo(new (int, decimal?)[] { (0, 51000m) }));
            Assert.That(Counts, Is.EqualTo(new (int, decimal?, decimal?, decimal?)[] { (0, 5, 5, 0) }));
        });
    }

    /// <summary>
    /// A temperature that can't be read was still called for, so its minute is one short with no gap. A minute with
    /// none at all has no temperature, never a 0.
    /// </summary>
    [Test]
    public async Task AnUnreadableTemperature_IsCalledForButNotRead()
    {
        _temperatureAt = at => at.TotalSeconds is 30 or >= 60 ? null : Warm;
        using var sampler = await StartAsync();
        await ReadEveryPeriodAsync(until: 115);
        await StopAsync(sampler);

        Assert.Multiple(() =>
        {
            Assert.That(Highest, Is.EqualTo(new (int, decimal?)[] { (0, Warm), (1, null) }));
            Assert.That(Counts,
                Is.EqualTo(new (int, decimal?, decimal?, decimal?)[] { (0, 12, 11, -1), (1, 12, 0, -12) }));
            Assert.That(Gaps, Is.Empty);
        });
    }

    /// <summary>
    /// A minute the sampler slept through has its rows too, empty, so no number is missing from the file.
    /// </summary>
    [Test]
    public async Task ASkippedMinute_IsWrittenEmptyUnderItsNumber()
    {
        using var sampler = await StartAsync();
        await ReadEveryPeriodAsync(until: 50);
        await AdvanceAsync(130);
        await StopAsync(sampler);

        Assert.Multiple(() =>
        {
            Assert.That(Highest, Is.EqualTo(new (int, decimal?)[] { (0, Warm), (1, null), (2, null), (3, Warm) }));
            Assert.That(Counts,
                Is.EqualTo(new (int, decimal?, decimal?, decimal?)[]
                {
                    (0, 12, 11, -1), (1, 12, 0, -12), (2, 12, 0, -12), (3, 1, 1, 0)
                }));
            Assert.That(Gaps, Is.EqualTo(new (int, decimal?, DateTimeOffset)[] { (3, 25, After(180)) }));
        });
    }

    /// <summary>
    /// After a late reading the next one comes too soon to count, but the heat it saw is still the minute's highest.
    /// </summary>
    [Test]
    public async Task AReadingTooSoonToCount_StillCountsTowardTheHighest()
    {
        _temperatureAt = at => at == TimeSpan.FromSeconds(10) ? 51000m : Warm;
        using var sampler = await StartAsync();
        await AdvanceAsync(8);
        await AdvanceAsync(2);
        await StopAsync(sampler);

        Assert.Multiple(() =>
        {
            Assert.That(Highest, Is.EqualTo(new (int, decimal?)[] { (0, 51000m) }));
            Assert.That(Counts, Is.EqualTo(new (int, decimal?, decimal?, decimal?)[] { (0, 3, 2, -1) }));
        });
    }

    /// <summary>
    /// A machine's timer may tick a touch before the time it was set for, and that reading still belongs to the minute
    /// it was due in.
    /// </summary>
    [Test]
    public async Task AnEarlyReading_CountsInTheMinuteItWasDueIn()
    {
        var clock = new ClockWithEarlyTicks(StartedAt);
        _clock = clock;
        using var sampler = await StartAsync();
        clock.TicksEarly = true;
        await ReadEveryPeriodAsync(until: 115);
        await StopAsync(sampler);

        Assert.That(Counts,
            Is.EqualTo(new (int, decimal?, decimal?, decimal?)[] { (0, 12, 12, 0), (1, 12, 12, 0) }));
    }

    /// <summary>
    /// A reading late enough to have missed one stands for the next one due, so it counts in that one's minute.
    /// </summary>
    [Test]
    public async Task AReadingAfterAMiss_CountsInTheMinuteItStandsFor()
    {
        using var sampler = await StartAsync();
        await ReadEveryPeriodAsync(until: 50);
        await AdvanceAsync(7.6);
        await AdvanceAsync(2.4);
        await ReadEveryPeriodAsync(until: 115);
        await StopAsync(sampler);

        Assert.Multiple(() =>
        {
            Assert.That(Counts,
                Is.EqualTo(new (int, decimal?, decimal?, decimal?)[] { (0, 12, 11, -1), (1, 12, 12, 0) }));
            Assert.That(Gaps, Is.EqualTo(new (int, decimal?, DateTimeOffset)[] { (1, 1, After(57.6)) }));
        });
    }

    /// <summary>The memory is read once in each minute that has a reading, and stands under that minute.</summary>
    [Test]
    public async Task TheMemory_IsReadOnceAMinute_UnderItsMinute()
    {
        using var sampler = await StartAsync();
        await ReadEveryPeriodAsync(until: 60);
        await AssertTheMemoryIsKeptAsync();
        await ReadEveryPeriodAsync(until: 65);
        await AdvanceAsync(130);
        await StopAsync(sampler);

        Assert.That(RowsOf("MemAvailable").Select(row => (row.Repeat, row.Unit, row.Observed, row.Utc)),
            Is.EqualTo(new (int, string, decimal?, DateTimeOffset)[]
            {
                (0, "kB", 0, After(0)), (1, "kB", 60, After(60)), (3, "kB", 195, After(195)),
                (3, "kB", 195, After(195))
            }));
    }

    /// <summary>
    /// The stop reads the memory once more, so what happened after the last minute's reading is kept with its own time.
    /// </summary>
    [Test]
    public async Task TheStop_ReadsTheMemoryOnceMore()
    {
        using var sampler = await StartAsync();
        await ReadEveryPeriodAsync(until: 60);
        await AssertTheMemoryIsKeptAsync();
        await ReadEveryPeriodAsync(until: 65);
        _clock.Advance(TimeSpan.FromSeconds(2));
        await StopAsync(sampler);

        Assert.That(RowsOf("MemAvailable").Select(row => (row.Repeat, row.Observed, row.Utc)),
            Is.EqualTo(new (int, decimal?, DateTimeOffset)[]
            {
                (0, 0, After(0)), (1, 60, After(60)), (1, 67, After(67))
            }));
    }

    /// <summary>
    /// A memory row refused at the stop is thrown. The last minute's heat is written by then, and nothing says that the
    /// vitals ended whole.
    /// </summary>
    [Test]
    public async Task AMemoryRowRefusedAtTheStop_IsThrown_AndTheHeatIsKept()
    {
        var refusal = new IOException("the row is refused");
        using var sampler = await StartAsync(row =>
        {
            if (row is { Instrument: "MemAvailable", Observed: > 0 }) throw refusal;
            _rows.Enqueue(row);
        });
        await ReadEveryPeriodAsync(until: 10);

        var thrown = await StopThatFailsAsync(sampler);

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.SameAs(refusal));
            Assert.That(Counts, Is.EqualTo(new (int, decimal?, decimal?, decimal?)[] { (0, 3, 3, 0) }));
            Assert.That(_rows.Last().Instrument, Is.EqualTo("cpu-thermal readings"), "the last row kept");
        });
    }

    /// <summary>
    /// A run whose vitals were followed to its end says so in its very last row, with the readings the whole run called
    /// for and got. So a file cut short shows it.
    /// </summary>
    [Test]
    public async Task TheLastRow_SaysTheVitalsEnded()
    {
        _temperatureAt = at => at == TimeSpan.FromSeconds(10) ? null : Warm;
        using var sampler = await StartAsync();
        await ReadEveryPeriodAsync(until: 110);
        await AdvanceAsync(30);
        await ReadEveryPeriodAsync(until: 145);
        _clock.Advance(TimeSpan.FromSeconds(2));
        await StopAsync(sampler);

        Assert.Multiple(() =>
        {
            Assert.That(_rows.Last().WriteAsLine(),
                Is.EqualTo("pi-vitals,2,2026-12-24T08:02:27.0000000Z,vitals ended,count,30,24,-6,\n"));
            Assert.That(RowsOf("vitals ended").Count(), Is.EqualTo(1), "times it is written");
        });
    }

    /// <summary>Each row is a sample of the Pi with its time in UTC, whatever zone the machine is set to.</summary>
    [Test]
    public async Task ARow_IsASampleOfThePi_InUtc()
    {
        using var sampler = await StartAsync();
        await ReadEveryPeriodAsync(until: 60);
        await StopAsync(sampler);

        Assert.Multiple(() =>
        {
            Assert.That(_rows.Take(4).Select(row => row.WriteAsLine()),
                Is.EqualTo(new[]
                {
                    "pi-vitals,0,2026-12-24T08:00:00.0000000Z,MemAvailable,kB,,0,,\n",
                    "pi-vitals,0,2026-12-24T08:00:00.0000000Z,Nagwag.Watched VmRSS,kB,,,,\n",
                    "pi-vitals,0,2026-12-24T08:01:00.0000000Z,cpu-thermal,millidegrees Celsius,,48312,,\n",
                    "pi-vitals,0,2026-12-24T08:01:00.0000000Z,cpu-thermal readings,count,12,12,0,\n"
                }));
            Assert.That(_rows.Select(row => row.Utc.Offset), Is.All.EqualTo(TimeSpan.Zero));
        });
    }

    /// <summary>A row that can't be kept ends the sampler, and whoever stops it hears why.</summary>
    [Test]
    public async Task AFailedRow_StopsTheSampler_AndTheStopThrowsIt()
    {
        var refusal = new IOException("the row is refused");
        int tried = 0;
        using var sampler = await StartAsync(_ =>
        {
            if (Interlocked.Increment(ref tried) >= 3) throw refusal;
        });
        await ReadEveryPeriodAsync(until: 60);
        _clock.Advance(TimeSpan.FromSeconds(60));

        var thrown = await StopThatFailsAsync(sampler);

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.SameAs(refusal));
            Assert.That(tried, Is.EqualTo(3), "rows tried");
        });
    }

    /// <summary>
    /// Once a case's row couldn't be written the run's file takes no more, so a sampler can't start on it either.
    /// </summary>
    [Test]
    public void AfterACasesFailedWrite_TheSamplersStartThrowsTheRunsRefusal()
    {
        string folder = Directory.CreateTempSubdirectory("nagwag-vitals-").FullName;
        try
        {
            var measurements = new BenchMeasurements(_ => folder,
                (_, _, _) => throw new IOException("the disk is full"));
            Assert.That(() => measurements.Append(new MeasurementRow("c1", 1, StartedAt, "meter", "V")),
                Throws.TypeOf<IOException>());
            using var sampler = SamplerOver(measurements.Append);

            Assert.That(sampler.Start, Throws.TypeOf<IOException>().With.Message.Contains("so it takes no more"));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>The stop doesn't wait for the next reading, and none comes after it.</summary>
    [Test]
    public async Task TheStop_EndsTheLoop_WithinOnePeriod()
    {
        using var sampler = await StartAsync();

        await StopAsync(sampler);

        _clock.Advance(TimeSpan.FromSeconds(10));
        Assert.That(_readings.Keys, Is.EqualTo(new[] { TimeSpan.Zero }), "when readings were taken");
    }

    /// <summary>What each minute called for, what it got and the difference, in the order they were written.</summary>
    private List<(int Minute, decimal? CalledFor, decimal? Read, decimal? Deviation)> Counts =>
        RowsOf("cpu-thermal readings").Select(row => (row.Repeat, row.Expected, row.Observed, row.Deviation)).ToList();

    /// <summary>The highest temperature of each minute.</summary>
    private List<(int Minute, decimal? Highest)> Highest =>
        RowsOf("cpu-thermal").Select(row => (row.Repeat, row.Observed)).ToList();

    /// <summary>Each gap, with the minute it ended in, the readings it cost and when it ended.</summary>
    private List<(int Minute, decimal? Missed, DateTimeOffset EndedAt)> Gaps =>
        RowsOf("cpu-thermal gap").Select(row => (row.Repeat, row.Observed, row.Utc)).ToList();

    /// <summary>The rows written of one instrument.</summary>
    private IEnumerable<MeasurementRow> RowsOf(string instrument) => _rows.Where(row => row.Instrument == instrument);

    /// <summary>The moment this many seconds after the first reading.</summary>
    private static DateTimeOffset After(double seconds) => StartedAt.AddSeconds(seconds);

    /// <summary>How long the clock has run since the first reading.</summary>
    private TimeSpan Elapsed => _clock.GetUtcNow() - StartedAt;

    /// <summary>A sampler of a pretend Pi that has taken its first reading, its rows kept here or handed on.</summary>
    private async Task<PiVitalsSampler> StartAsync(Action<MeasurementRow>? append = null)
    {
        var sampler = SamplerOver(append ?? Keep);
        sampler.Start();
        await AssertTheReadingIsTakenAsync();

        return sampler;
    }

    /// <summary>A sampler of the pretend Pi, not started, which hands its rows on to this.</summary>
    private PiVitalsSampler SamplerOver(Action<MeasurementRow> append) =>
        new(ReadTemperature, ReadMemory, append, _clock);

    /// <summary>Keeps a row, with a word to the test once it was the last of a look at the memory.</summary>
    private void Keep(MeasurementRow row)
    {
        _rows.Enqueue(row);
        if (row.Instrument == LastOfTheMemory) MemoryKeptAt(row.Utc).TrySetResult();
    }

    /// <summary>The pretend Pi's temperature at this moment, with a word to the test that it was read.</summary>
    private decimal? ReadTemperature()
    {
        var at = Elapsed;
        ReadingAt(at).TrySetResult();

        return _temperatureAt(at);
    }

    /// <summary>
    /// The pretend Pi's memory, which tells the time it was read, and a watched program's that can't be read.
    /// </summary>
    private IReadOnlyList<PiVitalsReader.Reading> ReadMemory() =>
    [
        new(VitalsInstrument.MemoryAvailable, "kB", (decimal)Elapsed.TotalSeconds),
        new(VitalsInstrument.ResidentMemory, "kB", null) { Program = "Nagwag.Watched" }
    ];

    /// <summary>Moves the clock in one go, and waits for the reading that follows.</summary>
    private async Task AdvanceAsync(double seconds)
    {
        _clock.Advance(TimeSpan.FromSeconds(seconds));
        await AssertTheReadingIsTakenAsync();
    }

    /// <summary>
    /// Moves the clock a period at a time, a reading taken at each, until this many seconds have passed.
    /// </summary>
    private async Task ReadEveryPeriodAsync(double until)
    {
        while (Elapsed.TotalSeconds < until) await AdvanceAsync(5);
    }

    /// <summary>Waits for the reading at the clock's present time.</summary>
    private Task AssertTheReadingIsTakenAsync() =>
        AssertItEndsAsync(ReadingAt(Elapsed).Task, $"the reading at {Elapsed.TotalSeconds} s is taken");

    /// <summary>
    /// Waits until the reading at the clock's present time has kept what it read of the memory, the last thing it does.
    /// </summary>
    private Task AssertTheMemoryIsKeptAsync() =>
        AssertItEndsAsync(MemoryKeptAt(_clock.GetUtcNow()).Task, $"the memory at {Elapsed.TotalSeconds} s is kept");

    /// <summary>What is set once a reading is taken at this time.</summary>
    private TaskCompletionSource ReadingAt(TimeSpan at) =>
        _readings.GetOrAdd(at, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));

    /// <summary>What is set once the rows of the memory read at this time are kept.</summary>
    private TaskCompletionSource MemoryKeptAt(DateTimeOffset utc) =>
        _memoriesKept.GetOrAdd(utc, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));

    /// <summary>Stops the sampler, whose rows are then all written.</summary>
    private static Task StopAsync(PiVitalsSampler sampler) =>
        AssertItEndsAsync(sampler.StopAsync(), "the sampler stops");

    /// <summary>Stops a sampler that couldn't keep a row, and gives what its stop threw.</summary>
    private static async Task<Exception?> StopThatFailsAsync(PiVitalsSampler sampler)
    {
        var stop = sampler.StopAsync();
        await AssertItEndsAsync(Task.WhenAny(stop), "the sampler stops");

        return stop.Exception?.InnerException;
    }

    /// <summary>Waits for work that should end, and fails by its name when it doesn't.</summary>
    private static async Task AssertItEndsAsync(Task work, string what)
    {
        await Task.WhenAny(work, Task.Delay(Patience)).ConfigureAwait(false);

        Assert.That(work.IsCompleted, $"in time, {what}");
        await work.ConfigureAwait(false);
    }

    /// <summary>A clock whose ticks can come a fifth of a millisecond before the time they were set for.</summary>
    private sealed class ClockWithEarlyTicks(DateTimeOffset start) : FakeTimeProvider(start)
    {
        /// <summary>Whether they do.</summary>
        public bool TicksEarly { get; set; }

        /// <inheritdoc />
        public override long GetTimestamp() =>
            base.GetTimestamp() - (TicksEarly ? TimestampFrequency / 5000 : 0);
    }
}
