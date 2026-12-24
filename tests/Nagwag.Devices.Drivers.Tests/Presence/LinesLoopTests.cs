using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.HeatSensor;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Presence.Radar;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Drivers.Tests.Presence;

/// <summary>
/// The driver's loop over the two lines: both read once a period and no sooner, a line that can't be read leaving
/// only its own part unknown, and a journal that throws never ending it.
/// </summary>
public sealed class LinesLoopTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);
    private static readonly TimeSpan Period = TimeSpan.FromMilliseconds(500);
    private static readonly RadarReport Nobody = new(RadarTargetState.None, 0, 0, 0, 0, 0);

    private static readonly PresenceLimits Limits = new(Period, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30), 3,
        TimeSpan.FromHours(24), TimeSpan.FromSeconds(2), 5, 3, TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(6),
        TimeSpan.FromSeconds(2));

    private CancellationTokenSource _stopping = null!;
    private BenchClock _clock = null!;
    private PretendSensorLine _pir = null!;
    private PretendSensorLine _radarOut = null!;
    private RecordingPresenceJournal _journal = null!;
    private HeatSensorWatch _heat = null!;
    private RadarWatch _radar = null!;
    private Task _running = Task.CompletedTask;

    /// <summary>Fresh lines and watches for each test, the loop not yet started.</summary>
    [SetUp]
    public void MakeTheLines()
    {
        _stopping = new CancellationTokenSource();
        _clock = new BenchClock(new DateTimeOffset(2026, 12, 21, 22, 0, 0, TimeSpan.Zero));
        _pir = new PretendSensorLine();
        _radarOut = new PretendSensorLine();
        _journal = new RecordingPresenceJournal();
        _heat = new HeatSensorWatch(Limits, _clock);
        _radar = new RadarWatch(Limits, _clock);
    }

    /// <summary>Stops the loop and waits for it, at most a while.</summary>
    [TearDown]
    public async Task StopTheLoopAsync()
    {
        await _stopping.CancelAsync();
        await Task.WhenAny(_running, Task.Delay(LightsBench.Wait));
        _stopping.Dispose();
    }

    /// <summary>Both lines are read at the end of each period, not a tick before.</summary>
    [Test]
    public async Task BothLines_AreReadEachPeriod_NotATickBefore()
    {
        Start();

        _clock.Advance(Period - Tick);
        await Task.Delay(TimeSpan.FromMilliseconds(50));
        var readsOneTickShort = (_pir.Reads, _radarOut.Reads);
        _clock.Advance(Tick);
        await ReadsReachAsync(1);

        Assert.That((readsOneTickShort, _pir.Reads), Is.EqualTo(((0, 0), 1)));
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
        Start();

        await AdvanceAndReadAsync(1);
        await AdvanceAndReadAsync(2);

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
        Start();

        for (var read = 1; read <= 20; read++)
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
    /// a new failure is a new spell.
    /// </summary>
    [Test]
    public async Task EachSpellALineCantBeRead_IsNotedOnce_WithItsFailure()
    {
        _pir.FailReads();
        _radarOut.FailReads();
        Start();
        for (var read = 1; read <= 3; read++)
            await AdvanceAndReadAsync(read);

        _pir.Set(false);
        _radarOut.Set(false);
        await AdvanceAndReadAsync(4);
        _pir.FailReads();
        _radarOut.FailReads();
        await AdvanceAndReadAsync(5);
        // The loop notes a read's changes before its next read, so the sixth read, failed too, has seen the fifth's.
        await AdvanceAndReadAsync(6);

        Assert.That(_journal.Notes.Select(note => (note.Part, note.Cause, note.Failure is IOException)),
            Is.EqualTo(new[]
            {
                (DevicePart.HeatSensor, PresenceCause.HeatSensorLineUnreadable, true),
                (DevicePart.Radar, PresenceCause.RadarLineUnreadable, true),
                (DevicePart.HeatSensor, PresenceCause.HeatSensorLineUnreadable, true),
                (DevicePart.Radar, PresenceCause.RadarLineUnreadable, true)
            }));
    }

    /// <summary>A journal that throws never ends the loop: the fault is kept, and the lines are read after.</summary>
    [Test]
    public async Task AJournalThatThrows_NeverEndsTheLoop()
    {
        _journal.Break();
        _pir.Set(true);
        Start();
        await AdvanceAndReadAsync(1);

        _clock.Advance(TimeSpan.FromSeconds(11));
        await ReadsReachAsync(2);
        await AdvanceAndReadAsync(3);

        Assert.That((_journal.Causes, _pir.Reads >= 3),
            Is.EqualTo((new[] { PresenceCause.HeatSensorStuckHigh }, true)));
    }

    /// <summary>Starts the loop, which has made its timer by the time this returns.</summary>
    private void Start()
    {
        var loop = new LinesLoop(_pir, _radarOut, _heat, _radar, Limits, _journal, _clock);
        _running = loop.RunAsync(_stopping.Token);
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
