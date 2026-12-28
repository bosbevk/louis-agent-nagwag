using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.HeatSensor;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Presence.Radar;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Drivers.Tests.Presence.Hardware;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Drivers.Tests.Presence;

/// <summary>
/// The driver's loops over the two lines: both read at once and then once a period, no sooner, a line that can't be
/// read leaving only its own part unknown and noted now and then, never at every spell, and a journal that throws never
/// ending them.
/// </summary>
public sealed class LinesLoopTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);
    private static readonly TimeSpan Period = TimeSpan.FromMilliseconds(500);
    private static readonly RadarReport Nobody = new(RadarTargetState.None, 0, 0, 0, 0, 0);

    private static readonly PresenceLimits Limits = SampleLimits.Limits(linesPeriod: Period);

    private CancellationTokenSource _stopping = null!;
    private BenchClock _clock = null!;
    private long _start;
    private PretendSensorLine _pir = null!;
    private PretendSensorLine _radarOut = null!;
    private RecordingPresenceJournal _journal = null!;
    private HeatSensorWatch _heat = null!;
    private RadarWatch _radar = null!;
    private Task _running = Task.CompletedTask;

    /// <summary>Fresh lines and watches for each test, the loops not yet started.</summary>
    [SetUp]
    public void MakeTheLines()
    {
        _stopping = new CancellationTokenSource();
        _clock = new BenchClock(new DateTimeOffset(2026, 12, 21, 22, 0, 0, TimeSpan.Zero));
        _start = _clock.GetTimestamp();
        _pir = new PretendSensorLine();
        _radarOut = new PretendSensorLine();
        _journal = new RecordingPresenceJournal();
        _heat = new HeatSensorWatch(Limits, _clock);
        _radar = new RadarWatch(Limits, _clock);
    }

    /// <summary>Stops the loops and waits for them, at most a while.</summary>
    [TearDown]
    public async Task StopTheLoopsAsync()
    {
        await _stopping.CancelAsync();
        await Task.WhenAny(_running, Task.Delay(LightsBench.Wait));
        _stopping.Dispose();
    }

    /// <summary>Both lines are read at once and then at the end of each period, not a tick before.</summary>
    [Test]
    public async Task BothLines_AreReadAtOnce_ThenEachPeriod_NotATickBefore()
    {
        await StartAsync();

        _clock.Advance(Period - Tick);
        await Task.Delay(TimeSpan.FromMilliseconds(50));
        var readsOneTickShort = (_pir.Reads, _radarOut.Reads);
        _clock.Advance(Tick);
        await ReadsReachAsync(2);

        Assert.That((readsOneTickShort, _pir.Reads, _radarOut.Reads), Is.EqualTo(((1, 1), 2, 2)));
    }

    /// <summary>
    /// A heat sensor line that can't be read leaves the heat sensor unanswered, while the radar's line is still read
    /// into the radar's sighting.
    /// </summary>
    [Test]
    public async Task APirLineThatCantBeRead_LeavesOnlyTheHeatSensorUnknown()
    {
        _pir.Set(true);
        _heat.Observe(false, _clock.GetTimestamp());
        _pir.FailReads();
        _radarOut.Set(true);
        await StartAsync();

        await AdvanceAndReadAsync(2);
        await AdvanceAndReadAsync(3);

        var now = _clock.GetTimestamp();
        Assert.That((_heat.Report(now), _radar.Reading(now)), Is.EqualTo((
            new PartHealth(DevicePart.HeatSensor, PartCondition.Unavailable, PartReason.NoResponse),
            new RadarReading(true, null))));
    }

    /// <summary>
    /// A radar line read high against frames that see nobody is a disagreement that faults the radar past its bound;
    /// a line that fails after one such read doesn't hide it, one that never read is lost past the same bound, and the
    /// heat sensor stays ok throughout.
    /// </summary>
    [TestCase(20, PartReason.BadReadings)]
    [TestCase(1, PartReason.BadReadings)]
    [TestCase(0, PartReason.NoResponse)]
    public async Task ARadarLineAtOddsOrLost_FaultsTheRadarAlone(int goodReads, PartReason reason)
    {
        _radarOut.Set(true);
        for (var frame = 0; frame < 3; frame++)
            _radar.ObserveFrame(Nobody, _clock.GetTimestamp());

        // The first read comes with the start, so a line that never read fails before it.
        if (goodReads == 0) _radarOut.FailReads();
        await StartAsync();

        for (var read = 2; read <= 20; read++)
        {
            if (read == goodReads + 1) _radarOut.FailReads();
            await AdvanceAndReadAsync(read);
            _radar.ObserveFrame(Nobody, _clock.GetTimestamp());
        }

        var now = _clock.GetTimestamp();
        Assert.That((_radar.Report(now).Reason, _heat.Report(now)),
            Is.EqualTo(((PartReason?)reason, PartHealth.Ok(DevicePart.HeatSensor))));
    }

    /// <summary>
    /// Each line's spell of failed reads is noted once, for its own part, with the failure behind it; a good read then
    /// a new failure is a new spell, noted again once a minute has passed since the last.
    /// </summary>
    [Test]
    public void EachSpellALineCantBeRead_IsNotedOnce_WithItsFailure()
    {
        var loop = MakeTheLoop();
        _pir.FailReads();
        _radarOut.FailReads();
        foreach (var at in new[] { 0, 0.5, 1 })
            ReadAt(loop, at);

        _pir.Set(false);
        _radarOut.Set(false);
        ReadAt(loop, 1.5);
        _pir.FailReads();
        _radarOut.FailReads();
        ReadAt(loop, 60);
        ReadAt(loop, 60.5);

        Assert.That(_journal.Notes.Select(note => (note.Part, note.Cause, note.Failure is IOException)),
            Is.EqualTo(new[]
            {
                (DevicePart.HeatSensor, PresenceCause.HeatSensorLineUnreadable, true),
                (DevicePart.Radar, PresenceCause.RadarLineUnreadable, true),
                (DevicePart.HeatSensor, PresenceCause.HeatSensorLineUnreadable, true),
                (DevicePart.Radar, PresenceCause.RadarLineUnreadable, true)
            }));
    }

    /// <summary>
    /// A line whose every other read fails, read ten times a second for just under three minutes, is noted at once and
    /// then only once a minute, whichever line it is.
    /// </summary>
    [TestCase(DevicePart.HeatSensor)]
    [TestCase(DevicePart.Radar)]
    public void ALineFailingEveryOtherRead_IsNotedOnceAMinute(DevicePart part)
    {
        var loop = MakeTheLoop();
        var line = part == DevicePart.HeatSensor ? _pir : _radarOut;
        List<double> notedAt = [];

        for (var read = 0; read < 1800; read++)
        {
            if (read % 2 == 0) line.FailReads();
            else line.Set(false);
            ReadAt(loop, read / 10.0);
            if (_journal.Notes.Count > notedAt.Count) notedAt.Add(read / 10.0);
        }

        Assert.That((notedAt, _journal.Notes.Select(note => note.Part).Distinct()),
            Is.EqualTo((new[] { 0.0, 60, 120 }, new[] { part })));
    }

    /// <summary>
    /// One line's note holds back neither the other line's nor a fault's: within a minute of the heat sensor's failed
    /// read, the radar's is noted, and the heat sensor's stuck line both times it sticks.
    /// </summary>
    [Test]
    public void AnUnreadableNote_HoldsBackNoOtherNote()
    {
        var loop = MakeTheLoop();
        _pir.FailReads();
        ReadAt(loop, 0);
        _radarOut.FailReads();
        _pir.Set(true);
        ReadAt(loop, 1);
        ReadAt(loop, 11.5);

        // A check shows the fault, the line's lows clear it, and it sticks again.
        _heat.Report(_clock.GetTimestamp());
        _pir.Set(false);
        ReadAt(loop, 12);
        ReadAt(loop, 42);
        _pir.Set(true);
        ReadAt(loop, 52.5);

        Assert.That(_journal.Causes, Is.EqualTo(new[]
        {
            PresenceCause.HeatSensorLineUnreadable, PresenceCause.RadarLineUnreadable,
            PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered, PresenceCause.HeatSensorStuckHigh
        }));
    }

    /// <summary>A journal that throws never ends a loop: the fault is kept, and the lines are read after.</summary>
    [Test]
    public async Task AJournalThatThrows_NeverEndsALoop()
    {
        _journal.Break();
        _pir.Set(true);
        await StartAsync();
        await AdvanceAndReadAsync(2);

        _clock.Advance(TimeSpan.FromSeconds(11));
        await ReadsReachAsync(3);
        await AdvanceAndReadAsync(4);

        Assert.That((_journal.Causes, _pir.Reads >= 4),
            Is.EqualTo((new[] { PresenceCause.HeatSensorStuckHigh }, true)));
    }

    /// <summary>
    /// Starts the loops and waits for each line's first read. Each loop has made its timer before that read, so the
    /// clock may move from here on.
    /// </summary>
    private async Task StartAsync()
    {
        var loops = MakeTheLoop();
        _running = loops.RunAsync(_stopping.Token);
        await loops.FirstReads.WaitAsync(LightsBench.Wait);
    }

    /// <summary>The loops over the two lines, which read nothing until they are told.</summary>
    private LinesLoop MakeTheLoop() => new(_pir, _radarOut, _heat, _radar, Limits, _journal, _clock);

    /// <summary>Moves the clock to that many seconds from the start, and reads each line once there.</summary>
    private void ReadAt(LinesLoop loop, double seconds)
    {
        _clock.Advance(TimeSpan.FromSeconds(seconds) - _clock.GetElapsedTime(_start));
        loop.ReadHeatLine();
        loop.ReadRadarLine();
    }

    /// <summary>Moves the clock a period, and waits for the reads to reach that count.</summary>
    private async Task AdvanceAndReadAsync(int reads)
    {
        _clock.Advance(Period);
        await ReadsReachAsync(reads);
    }

    /// <summary>Waits until both lines have been read that many times, failing the test if they never are.</summary>
    private async Task ReadsReachAsync(int reads) =>
        await LightsBench.EventuallyAsync(() => _pir.Reads >= reads && _radarOut.Reads >= reads);
}
