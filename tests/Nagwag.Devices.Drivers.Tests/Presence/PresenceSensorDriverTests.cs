using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Drivers.Tests.Presence.Hardware;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Drivers.Tests.Presence;

/// <summary>
/// The presence sensor's driver over the pretend lines and radar: each line and the radar's frames read into their
/// own half, a part that turns faulty thrown once at the next read, a line that hangs holding up its own sensor alone,
/// a caller that gives up stopping nothing, and the stop ending every loop by the caller's deadline.
/// </summary>
public sealed class PresenceSensorDriverTests
{
    /// <summary>How long real time is given for the sensors to say what a test waits for.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(3);

    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);
    private static readonly TimeSpan LinesPeriod = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan StuckHighBound = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan StaleAge = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan HeatLineStaleAge = TimeSpan.FromSeconds(2);
    private static readonly RadarReport Nobody = new(RadarTargetState.None, 0, 0, 0, 0, 0);
    private static readonly RadarReport SomeoneAt150 = new(RadarTargetState.Moving, 150, 60, 0, 0, 150);
    private static readonly PartHealth RadarOk = PartHealth.Ok(DevicePart.Radar);
    private static readonly PartHealth HeatOk = PartHealth.Ok(DevicePart.HeatSensor);

    private static readonly PartHealth RadarUnheard =
        new(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse);

    private static readonly PartHealth HeatUnheard =
        new(DevicePart.HeatSensor, PartCondition.Unavailable, PartReason.NoResponse);

    private Bench _bench = null!;

    /// <summary>A fresh driver for each test, not yet started.</summary>
    [SetUp]
    public void MakeTheBench() => _bench = new Bench(new PretendRadarPort());

    /// <summary>Lets go of any read or write a test left held, then lets the driver go, so its loops end.</summary>
    [TearDown]
    public async Task DisposeTheDriverAsync()
    {
        _bench.Pir.LetGo();
        _bench.RadarOut.LetGo();
        _bench.Journal.LetGo();
        await _bench.Driver.DisposeAsync();
    }

    /// <summary>
    /// Before the radar sends a frame its line alone says someone is there, at no distance, while its health stays
    /// unanswered; the heat sensor's line is its own half.
    /// </summary>
    [Test]
    public async Task BeforeAnyFrame_TheRadarsLineAlone_IsSomeoneAtNoDistance_ButNeverOk()
    {
        _bench.Pir.Set(true);
        _bench.RadarOut.Set(true);
        await _bench.Driver.QualifyAsync(CancellationToken.None);

        var reading = await _bench.Driver.ReadAsync(CancellationToken.None);
        var health = await _bench.Driver.CheckHealthAsync(CancellationToken.None);

        Assert.That((reading, health), Is.EqualTo((
            new PresenceReading(new RadarReading(true, null), new HeatReading(true)),
            new[] { RadarUnheard, HeatOk })));
    }

    /// <summary>Good frames bring the radar up, and its half then carries the frames' distance.</summary>
    [Test]
    public async Task GoodFrames_BringTheRadarUp_WithTheirDistance()
    {
        _bench.RadarOut.Set(true);
        await _bench.Driver.QualifyAsync(CancellationToken.None);

        await _bench.BringTheRadarUpAsync(SomeoneAt150);
        var reading = await _bench.Driver.ReadAsync(CancellationToken.None);
        var health = await _bench.Driver.CheckHealthAsync(CancellationToken.None);

        Assert.That((reading, health), Is.EqualTo((
            new PresenceReading(new RadarReading(true, 1.5), new HeatReading(false)),
            new[] { RadarOk, HeatOk })));
    }

    /// <summary>The heat sensor's line stuck high past its bound is a fault the driver's loop finds.</summary>
    [Test]
    public async Task ThePirsLineStuckHigh_IsAFault_FoundByTheDriversLoop()
    {
        _bench.Pir.Set(true);
        await _bench.Driver.QualifyAsync(CancellationToken.None);

        _bench.Clock.Advance(StuckHighBound + LinesPeriod);
        await LightsBench.EventuallyAsync(() => _bench.Journal.Causes.Contains(PresenceCause.HeatSensorStuckHigh));
        var health = await _bench.Driver.CheckHealthAsync(CancellationToken.None);
        await _bench.Driver.NotesWritten.WaitAsync(LightsBench.Wait);

        // The radar's link, silent all that time, may be noted lost beside it, so only the heat sensor's notes count.
        var heatNotes = _bench.Journal.Notes.Where(note => note.Part == DevicePart.HeatSensor);
        Assert.That((heatNotes, health[1]), Is.EqualTo((
            new[] { new PresenceNote(DevicePart.HeatSensor, PresenceCause.HeatSensorStuckHigh) },
            new PartHealth(DevicePart.HeatSensor, PartCondition.Unavailable, PartReason.BadReadings))));
    }

    /// <summary>
    /// A part that turns faulty is thrown once, at the first read after, naming the part and why; every read after
    /// answers both halves again, the working heat sensor's included.
    /// </summary>
    [Test]
    public async Task APartTurningFaulty_IsThrownOnce_AtTheNextRead_ThenBothHalvesAnswer()
    {
        _bench.Pir.Set(true);
        await _bench.Driver.QualifyAsync(CancellationToken.None);
        await _bench.BringTheRadarUpAsync(Nobody);
        var whileOk = await _bench.Driver.ReadAsync(CancellationToken.None);

        _bench.Clock.Advance(StaleAge);
        var onset = Assert.ThrowsAsync<PartFailedException>(() => _bench.Driver.ReadAsync(CancellationToken.None));
        var after = await _bench.Driver.ReadAsync(CancellationToken.None);
        var again = await _bench.Driver.ReadAsync(CancellationToken.None);

        var someoneWarm = new PresenceReading(new RadarReading(false, 0), new HeatReading(true));
        Assert.That((whileOk, onset?.Part, onset?.Reason, after, again),
            Is.EqualTo((someoneWarm, DevicePart.Radar, PartReason.NoResponse, someoneWarm, someoneWarm)));
    }

    /// <summary>
    /// A part a health check showed ok, with no read since, that then turns faulty is thrown once at the first read,
    /// since the service trusts what that check showed.
    /// </summary>
    [Test]
    public async Task APartACheckShowedOk_TurningFaultyBeforeAnyRead_IsThrownOnce()
    {
        await _bench.Driver.QualifyAsync(CancellationToken.None);
        await _bench.BringTheRadarUpAsync(Nobody);
        var health = await _bench.Driver.CheckHealthAsync(CancellationToken.None);

        _bench.Clock.Advance(StaleAge);
        var onset = Assert.ThrowsAsync<PartFailedException>(() => _bench.Driver.ReadAsync(CancellationToken.None));
        var next = async () => await _bench.Driver.ReadAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That((health, onset?.Part, onset?.Reason),
                Is.EqualTo((new[] { RadarOk, HeatOk }, DevicePart.Radar, PartReason.NoResponse)));
            Assert.That(next, Throws.Nothing);
        });
    }

    /// <summary>
    /// A radar that was thrown, came back and was seen ok by a read alone isn't thrown when it goes silent again: only
    /// a health check that shows it ok lets its next fault be thrown.
    /// </summary>
    [Test]
    public async Task ARadarSeenOkByAReadAlone_IsNotThrownAgain()
    {
        _bench.RadarOut.Set(true);
        await _bench.Driver.QualifyAsync(CancellationToken.None);
        await _bench.BringTheRadarUpAsync(SomeoneAt150);
        await _bench.Driver.ReadAsync(CancellationToken.None);

        // It goes silent, a check shows that, and good frames bring it back.
        _bench.Clock.Advance(StaleAge);
        var first = await OutcomeOfAsync(_bench.Driver.ReadAsync(CancellationToken.None));
        var shown = (await _bench.Driver.CheckHealthAsync(CancellationToken.None))[0];
        await _bench.BringTheRadarUpAsync(SomeoneAt150);
        var back = await OutcomeOfAsync(_bench.Driver.ReadAsync(CancellationToken.None));

        _bench.Clock.Advance(StaleAge);
        var second = await OutcomeOfAsync(_bench.Driver.ReadAsync(CancellationToken.None));
        var health = (await _bench.Driver.CheckHealthAsync(CancellationToken.None))[0];

        // A radar that is silent has only its line, which gives no distance.
        var nobodyWarm = new HeatReading(false);
        Assert.That((first, shown, back, second, health), Is.EqualTo((
            ((PresenceReading?)null, (DevicePart?)DevicePart.Radar), RadarUnheard,
            (new PresenceReading(new RadarReading(true, 1.5), nobodyWarm), (DevicePart?)null),
            (new PresenceReading(new RadarReading(true, null), nobodyWarm), (DevicePart?)null), RadarUnheard)));
    }

    /// <summary>Many reads at once after a part turns faulty see its onset thrown exactly once between them.</summary>
    [Test]
    public async Task ManyReadsAtOnce_AfterAPartTurnsFaulty_SeeOneThrow()
    {
        await _bench.Driver.QualifyAsync(CancellationToken.None);
        await _bench.BringTheRadarUpAsync(Nobody);
        await _bench.Driver.ReadAsync(CancellationToken.None);

        _bench.Clock.Advance(StaleAge);
        var reads = Enumerable.Range(0, 16)
            .Select(_ => Task.Run(() => ThrewAsync(_bench.Driver.ReadAsync(CancellationToken.None))));
        var threw = await Task.WhenAll(reads);

        Assert.That(threw.Count(thrown => thrown), Is.EqualTo(1));
    }

    /// <summary>
    /// A read or a check whose caller has given up does nothing and says so as a cancellation, and the loops carry
    /// on: frames sent after still bring the radar up.
    /// </summary>
    [Test]
    public async Task ACallerThatGaveUp_StopsNothing()
    {
        await _bench.Driver.QualifyAsync(CancellationToken.None);
        var givenUp = new CancellationToken(canceled: true);

        var read = async () => await _bench.Driver.ReadAsync(givenUp);
        var check = async () => await _bench.Driver.CheckHealthAsync(givenUp);
        Assert.Multiple(() =>
        {
            Assert.That(read, Throws.InstanceOf<OperationCanceledException>());
            Assert.That(check, Throws.InstanceOf<OperationCanceledException>());
        });
        await _bench.BringTheRadarUpAsync(Nobody);

        Assert.That(await _bench.Driver.CheckHealthAsync(CancellationToken.None),
            Is.EqualTo(new[] { RadarOk, HeatOk }));
    }

    /// <summary>
    /// A start with the radar's port failing still returns, never failing for one part: the radar shows no response
    /// and the heat sensor is ok.
    /// </summary>
    [Test]
    public async Task AStartWithThePortFailing_Returns_TheRadarUnheard_TheHeatSensorOk()
    {
        _bench.Port.FailNextOpen();

        await _bench.Driver.QualifyAsync(CancellationToken.None);
        await LightsBench.EventuallyAsync(() => _bench.Journal.Causes.Contains(PresenceCause.RadarLinkLost));
        var health = await _bench.Driver.CheckHealthAsync(CancellationToken.None);

        Assert.That(health, Is.EqualTo(new[] { RadarUnheard, HeatOk }));
    }

    /// <summary>
    /// A start that was called off before it began ends as a cancellation, and still begins the watching: both sensors
    /// come up by themselves. The stop ends all of it, and no line is read after.
    /// </summary>
    [Test]
    public async Task AStartCalledOffBeforeItBegan_StillBeginsTheWatching()
    {
        var ended = await StatusOfAsync(_bench.Driver.QualifyAsync(new CancellationToken(canceled: true)));
        await LightsBench.EventuallyAsync(() => _bench.HeatHealth == HeatOk);
        await _bench.BringTheRadarUpAsync(Nobody);
        var radar = _bench.RadarHealth;

        using var deadline = new CancellationTokenSource(LightsBench.Wait);
        await _bench.Driver.StopAsync(deadline.Token);
        var readsAtTheStop = (_bench.Pir.Reads, _bench.RadarOut.Reads);
        _bench.Clock.Advance(LinesPeriod * 4);
        await Task.Delay(TimeSpan.FromMilliseconds(50));

        Assert.That((ended, radar, (_bench.Pir.Reads, _bench.RadarOut.Reads), _bench.Port.Tries),
            Is.EqualTo((TaskStatus.Canceled, RadarOk, readsAtTheStop, 1)));
    }

    /// <summary>
    /// The heat sensor's first read hangs. The start waits for it until its line would be stale, not a tick longer, and
    /// then goes on; the radar notices somebody all the same, and the heat sensor is ok once its line answers.
    /// </summary>
    [Test]
    public async Task APirWhoseFirstReadHangs_HoldsNeitherTheStartNorTheRadar()
    {
        _bench.Pir.HoldReads();
        _bench.RadarOut.Set(true);

        var start = await _bench.StartAndReachItsWaitAsync();
        _bench.Clock.Advance(HeatLineStaleAge - Tick);
        await Task.Delay(TimeSpan.FromMilliseconds(50));
        var endedATickShort = start.IsCompleted;
        _bench.Clock.Advance(Tick);
        var ended = await StatusOfAsync(start);

        await _bench.BringTheRadarUpAsync(SomeoneAt150);
        var radar = (await _bench.Driver.ReadAsync(CancellationToken.None)).Radar;
        var whileHeld = await _bench.Driver.CheckHealthAsync(CancellationToken.None);
        _bench.Pir.LetGo();
        await LightsBench.EventuallyAsync(() => _bench.HeatHealth == HeatOk);

        Assert.That((endedATickShort, ended, radar, whileHeld), Is.EqualTo((
            false, TaskStatus.RanToCompletion, new RadarReading(true, 1.5), new[] { RadarOk, HeatUnheard })));
    }

    /// <summary>
    /// The radar line's first read hangs. The heat sensor notices somebody all the same, and the radar, whose frames
    /// keep coming, has lost its line a tick past its bound, until the line answers.
    /// </summary>
    [Test]
    public async Task ARadarLineWhoseFirstReadHangs_LeavesThePirWorking()
    {
        _bench.RadarOut.Set(true);
        _bench.RadarOut.HoldReads();
        var start = await _bench.StartAndReachItsWaitAsync();
        _bench.Clock.Advance(HeatLineStaleAge);
        await start.WaitAsync(LightsBench.Wait);
        await _bench.BringTheRadarUpAsync(SomeoneAt150);
        _bench.Pir.Set(true);

        // Each frame comes before the last is stale, so the radar's silence is never why it is unavailable.
        foreach (var centimetres in new[] { 160, 170, 180, 190 })
        {
            _bench.Clock.Advance(TimeSpan.FromSeconds(1.5));
            await _bench.SeeAsync(centimetres);
        }

        var atTheBound = await _bench.Driver.CheckHealthAsync(CancellationToken.None);
        var heat = (await _bench.Driver.ReadAsync(CancellationToken.None)).Heat;
        _bench.Clock.Advance(Tick);
        var pastIt = await _bench.Driver.CheckHealthAsync(CancellationToken.None);
        _bench.RadarOut.LetGo();
        await LightsBench.EventuallyAsync(() => _bench.IsUpAfterAFrameOf(SomeoneAt150));

        Assert.That((atTheBound, heat, pastIt), Is.EqualTo((
            new[] { RadarOk, HeatOk }, new HeatReading(true), new[] { RadarUnheard, HeatOk })));
    }

    /// <summary>
    /// A heat sensor read that never comes back leaves its last good read to age: at the stale age the sensor gives no
    /// response, thrown once at the next read, and the read let go brings it back.
    /// </summary>
    [Test]
    public async Task AHeatSensorReadThatHangs_GivesNoResponse_AtTheStaleAge()
    {
        await _bench.Driver.QualifyAsync(CancellationToken.None);
        var before = (await _bench.Driver.CheckHealthAsync(CancellationToken.None))[1];
        _bench.Pir.HoldReads();

        // A loop that waits for the tick runs on the thread that moves the clock, which then blocks in the held read.
        // One that only gets to its wait after the tick reads on its own thread, and the tick is over before that read.
        var ticking = Task.Run(() => _bench.Clock.Advance(LinesPeriod));
        await LightsBench.EventuallyAsync(() => _bench.Pir.HeldReads == 1);
        _bench.Clock.Advance(HeatLineStaleAge);
        var onset = Assert.ThrowsAsync<PartFailedException>(() => _bench.Driver.ReadAsync(CancellationToken.None));
        var unheard = (await _bench.Driver.CheckHealthAsync(CancellationToken.None))[1];
        _bench.Pir.LetGo();
        await ticking.WaitAsync(LightsBench.Wait);
        await LightsBench.EventuallyAsync(() => _bench.HeatHealth == HeatOk);

        Assert.That((before, onset?.Part, onset?.Reason, unheard),
            Is.EqualTo((HeatOk, DevicePart.HeatSensor, PartReason.NoResponse, HeatUnheard)));
    }

    /// <summary>
    /// The journal hangs for good, from before the start or in the middle of a run, as each of the three loops has
    /// something to tell: both lines that couldn't be read, and the radar that came up. Then somebody walks past, and
    /// both sensors say so, the radar with the distance.
    /// </summary>
    [Test]
    public async Task SomebodyWalksPast_WhileTheJournalHangs_AndBothSensorsSaySo([Values] bool fromTheStart)
    {
        if (fromTheStart) HangTheJournalAndFailTheLines();

        // The clock stands still, so a start that a journal holds would never end, and the test only looks at it.
        var started = await StatusOfAsync(Task.Run(() => _bench.Driver.QualifyAsync(CancellationToken.None)));
        Assert.That(started, Is.EqualTo(TaskStatus.RanToCompletion), "the start waits for no journal");
        if (!fromTheStart) HangTheJournalAndFailTheLines();
        var link = await _bench.OpenedAsync(1);

        // A loop that waits for the journal holds the thread that moves the clock, so that one is never the test's.
        var ticking = Task.Run(() => _bench.Clock.Advance(LinesPeriod));
        for (var sent = 0; sent < 3; sent++)
            link.Send(PretendRadarFrames.Of(Nobody));
        await LightsBench.EventuallyAsync(() =>
            _bench.RadarOut.Reads == 2 && (_bench.RadarHealth, _bench.HeatHealth) == (RadarOk, HeatUnheard));

        // The next move gives a loop its tick only once this one is over, and a loop that is held never lets it be.
        await Task.WhenAny(ticking, Task.Delay(Patience));

        // The heat sensor's failed read may be thrown once, which is this ask's to hear and not the walk's.
        await OutcomeOfAsync(_bench.Driver.ReadAsync(CancellationToken.None));

        _bench.Pir.Set(true);
        _bench.RadarOut.Set(true);
        link.Send(PretendRadarFrames.Of(SomeoneAt150));
        var walkingPast = Task.Run(() => _bench.Clock.Advance(LinesPeriod));
        var said = await ReadingOnceSomebodyIsThereAsync();
        _bench.Journal.LetGo();
        await Task.WhenAll(ticking, walkingPast).WaitAsync(LightsBench.Wait);

        Assert.That(said, Is.EqualTo(new PresenceReading(new RadarReading(true, 1.5), new HeatReading(true))));

        void HangTheJournalAndFailTheLines()
        {
            _bench.Journal.HoldWrites();
            _bench.Pir.FailReads();
            _bench.RadarOut.FailReads();
        }
    }

    /// <summary>
    /// The stop ends every loop and closes the link, a read held past its token included: after it, no line is read
    /// and the port is not opened again.
    /// </summary>
    [Test]
    public async Task TheStop_EndsEveryLoop_AndClosesTheLink()
    {
        await _bench.Driver.QualifyAsync(CancellationToken.None);
        var link = await _bench.OpenedAsync(1);
        link.IgnoreCancellation();
        await link.Waiting.WaitAsync(LightsBench.Wait);

        using var deadline = new CancellationTokenSource(LightsBench.Wait);
        await _bench.Driver.StopAsync(deadline.Token);
        var readsAtTheStop = _bench.Pir.Reads;
        _bench.Clock.Advance(LinesPeriod * 4);
        await Task.Delay(TimeSpan.FromMilliseconds(50));

        Assert.That((link.IsDisposed, _bench.Port.Tries, _bench.Pir.Reads), Is.EqualTo((true, 1, readsAtTheStop)));
    }

    /// <summary>
    /// A link that hangs on even its close never holds the stop: it walks away when the caller's token ends, as a
    /// cancellation, having asked the link to close.
    /// </summary>
    [Test]
    public async Task TheStop_WalksAwayAtTheCallersDeadline_FromALinkThatHangsOnItsClose()
    {
        var stuck = new StuckRadarPort();
        var bench = new Bench(stuck);
        await bench.Driver.QualifyAsync(CancellationToken.None);
        await stuck.Opened.WaitAsync(LightsBench.Wait);

        using var deadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        var stopping = bench.Driver.StopAsync(deadline.Token);

        Assert.That(async () => await stopping, Throws.InstanceOf<OperationCanceledException>());
        await Task.WhenAny(stuck.CloseAsked, Task.Delay(LightsBench.Wait));
        Assert.That(stuck.CloseAsked.IsCompleted, Is.True);
    }

    /// <summary>A stop before the start, given twice, leaves nothing to start: no line read, no port opened.</summary>
    [Test]
    public async Task AStopBeforeTheStart_GivenTwice_LeavesNothingToStart()
    {
        await _bench.Driver.StopAsync(CancellationToken.None);
        await _bench.Driver.StopAsync(CancellationToken.None);

        await _bench.Driver.QualifyAsync(CancellationToken.None);
        _bench.Clock.Advance(LinesPeriod * 2);
        await Task.Delay(TimeSpan.FromMilliseconds(50));

        Assert.That((_bench.Port.Tries, _bench.Pir.Reads), Is.EqualTo((0, 0)));
    }

    /// <summary>
    /// What the sensors say once both say that somebody is there, or what they still say when they never do.
    /// </summary>
    private async Task<PresenceReading> ReadingOnceSomebodyIsThereAsync()
    {
        long since = TimeProvider.System.GetTimestamp();
        PresenceReading said;
        do
        {
            said = await _bench.Driver.ReadAsync(CancellationToken.None);
            await Task.Yield();
        } while (said is not { Radar: { Detected: true, Metres: not null }, Heat.Detected: true }
                 && TimeProvider.System.GetElapsedTime(since) < Patience);

        return said;
    }

    /// <summary>How the task ended, waited for in real time, or how it stands when it never ends.</summary>
    private static async Task<TaskStatus> StatusOfAsync(Task task)
    {
        await Task.WhenAny(task, Task.Delay(LightsBench.Wait));
        return task.Status;
    }

    /// <summary>Whether the read ended by throwing a part's failure.</summary>
    private static async Task<bool> ThrewAsync(Task<PresenceReading> read) =>
        (await OutcomeOfAsync(read)).Thrown is not null;

    /// <summary>What the read answered, or the part whose failure it threw.</summary>
    private static async Task<(PresenceReading? Reading, DevicePart? Thrown)> OutcomeOfAsync(Task<PresenceReading> read)
    {
        try
        {
            return (await read, null);
        }
        catch (PartFailedException failure)
        {
            return (null, failure.Part);
        }
    }

    /// <summary>
    /// The driver over the pretend lines and a radar port, on the bench's clock, with three good frames to recover
    /// and every other limit as the reader's tests use them.
    /// </summary>
    private sealed class Bench
    {
        private static readonly PresenceLimits Limits = SampleLimits.Limits(linesPeriod: LinesPeriod,
            stuckHighBound: StuckHighBound, staleAge: StaleAge, reopenFirstDelay: TimeSpan.FromSeconds(1),
            reopenMaxDelay: TimeSpan.FromSeconds(4), heatLineStaleAge: HeatLineStaleAge);

        private readonly IRadarSerialPort _port;

        /// <summary>A driver over this port, not yet started.</summary>
        public Bench(IRadarSerialPort port)
        {
            _port = port;
            Driver = new PresenceSensorDriver(Pir, RadarOut, port, Limits, Journal, Clock);
        }

        /// <summary>The bench's clock, which only the test moves.</summary>
        public BenchClock Clock { get; } = new(new DateTimeOffset(2026, 12, 21, 22, 0, 0, TimeSpan.Zero));

        /// <summary>The heat sensor's pretend line.</summary>
        public PretendSensorLine Pir { get; } = new();

        /// <summary>The radar's pretend line.</summary>
        public PretendSensorLine RadarOut { get; } = new();

        /// <summary>The pretend radar's port, when the bench was given it.</summary>
        public PretendRadarPort Port => (PretendRadarPort)_port;

        /// <summary>Every note the driver sent.</summary>
        public RecordingPresenceJournal Journal { get; } = new();

        /// <summary>The driver under test.</summary>
        public PresenceSensorDriver Driver { get; }

        /// <summary>The link the port gave at that open, asserted to come in time.</summary>
        public async Task<PretendRadarConnection> OpenedAsync(int number)
        {
            var opened = Port.OpenedAsync(number);
            await Task.WhenAny(opened, Task.Delay(LightsBench.Wait));
            Assert.That(opened.IsCompleted, Is.True);
            return await opened;
        }

        /// <summary>
        /// Sends three good frames of this report on the first link, and waits until the radar has recovered once more.
        /// </summary>
        public async Task BringTheRadarUpAsync(RadarReport report)
        {
            var before = Recoveries;
            var link = await OpenedAsync(1);
            for (var sent = 0; sent < 3; sent++)
                link.Send(PretendRadarFrames.Of(report));
            await LightsBench.EventuallyAsync(() => Recoveries > before);
        }

        /// <summary>The radar's health, as a check answers it now.</summary>
        public PartHealth RadarHealth => Driver.CheckHealthAsync(CancellationToken.None).Result[0];

        /// <summary>The heat sensor's health, as a check answers it now.</summary>
        public PartHealth HeatHealth => Driver.CheckHealthAsync(CancellationToken.None).Result[1];

        /// <summary>
        /// Begins the start on a thread of its own, so one that hangs never holds the test, and waits until it has set
        /// how long it waits for the lines' first reads.
        /// </summary>
        public async Task<Task> StartAndReachItsWaitAsync()
        {
            var timers = Clock.OneShotTimersMade;
            var start = Task.Run(() => Driver.QualifyAsync(CancellationToken.None));
            var wait = await Clock.OneShotMadeAsync(timers, HeatLineStaleAge, LightsBench.Wait);
            Assert.That(wait, Is.Not.Null, "the start has a bound on its wait for the first reads");
            return start;
        }

        /// <summary>Sends a frame of somebody this far off, and waits until a reading says so.</summary>
        public async Task SeeAsync(int centimetres)
        {
            var link = await OpenedAsync(1);
            link.Send(PretendRadarFrames.Of(new RadarReport(RadarTargetState.Moving, centimetres, 60, 0, 0,
                centimetres)));
            await LightsBench.EventuallyAsync(() =>
                Driver.ReadAsync(CancellationToken.None).Result.Radar == new RadarReading(true, centimetres / 100.0));
        }

        /// <summary>Sends one more frame of this report, and answers whether a check finds the radar ok.</summary>
        public bool IsUpAfterAFrameOf(RadarReport report)
        {
            Port.OpenedAsync(1).Result.Send(PretendRadarFrames.Of(report));
            return RadarHealth == RadarOk;
        }

        /// <summary>How often the driver noted that the radar recovered.</summary>
        private int Recoveries => Journal.Causes.Count(cause => cause == PresenceCause.RadarRecovered);
    }
}
