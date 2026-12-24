using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Presence.Radar;
using Nagwag.Devices.Drivers.Presence.Radar.Loop;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Drivers.Tests.Presence.Radar.Loop;

/// <summary>
/// The radar's reader over the pretend serial port: frames reach the watch however the bytes are split, a lost link
/// is noted and opened again after a wait that grows to its cap, and the stop ends it quietly, a read that ignores
/// its token too.
/// </summary>
public sealed class RadarReaderLoopTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);
    private static readonly TimeSpan FirstDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan LongestDelay = TimeSpan.FromSeconds(4);

    // Unlike every wait the reader takes, since the bench's clock finds a one-shot timer by its length.
    private static readonly TimeSpan SilenceBound = TimeSpan.FromSeconds(6);
    private static readonly RadarReport Nobody = new(RadarTargetState.None, 0, 0, 0, 0, 0);
    private static readonly RadarReport SomeoneAt150 = new(RadarTargetState.Moving, 150, 60, 0, 0, 150);
    private Rig _rig = null!;

    /// <summary>A fresh reader for each test.</summary>
    [SetUp]
    public void MakeTheRig() => _rig = new Rig();

    /// <summary>Stops the reader again.</summary>
    [TearDown]
    public Task StopTheRigAsync() => _rig.StopAsync();

    /// <summary>Each report reaches the watch in the order it came, a frame split across three reads too.</summary>
    [Test]
    public async Task Reports_ReachTheWatchInOrder_EvenSplitAcrossReads()
    {
        _rig.Start();
        var link = await _rig.OpenedAsync(1);
        var someone = PretendRadarFrames.Of(SomeoneAt150);

        link.Send(PretendRadarFrames.Of(Nobody));
        link.Send(PretendRadarFrames.Of(Nobody));
        link.Send(someone[..5]);
        link.Send(someone[5..15]);
        link.Send(someone[15..]);
        await LightsBench.EventuallyAsync(() => _rig.Journal.Causes.Contains(PresenceCause.RadarRecovered));

        Assert.That((_rig.Watch.Report(_rig.Clock.GetTimestamp()), _rig.Watch.Reading(_rig.Clock.GetTimestamp())),
            Is.EqualTo((PartHealth.Ok(DevicePart.Radar), new RadarReading(true, 1.5))));
    }

    /// <summary>The frames the reader refuses reach the watch as refusals, so a run of them is a fault.</summary>
    [Test]
    public async Task RefusedFrames_ReachTheWatch()
    {
        _rig.Start();
        var link = await _rig.OpenedAsync(1);
        _rig.SendNobody(link, 3);

        for (var garbled = 0; garbled < 5; garbled++)
            link.Send(PretendRadarFrames.Garbled(Nobody));
        await LightsBench.EventuallyAsync(() => _rig.Journal.Causes.Contains(PresenceCause.RadarFramesRefused));

        Assert.That(_rig.Watch.Report(_rig.Clock.GetTimestamp()),
            Is.EqualTo(new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.BadReadings)));
    }

    /// <summary>
    /// A read that fails is a lost link, noted with its failure: the link is closed, and a fresh one opened after the
    /// first delay, not a tick before.
    /// </summary>
    [Test]
    public async Task AFailedRead_IsALostLink_OpenedAgainAfterTheFirstDelay()
    {
        _rig.Start();
        var first = await _rig.OpenedAsync(1);

        first.FailRead();
        var waiting = await _rig.Clock.OneShotMadeAsync(0, FirstDelay, LightsBench.Wait);
        _rig.Clock.Advance(FirstDelay - Tick);
        await Task.Delay(TimeSpan.FromMilliseconds(50));
        var triesOneTickShort = _rig.Port.Tries;
        _rig.Clock.Advance(Tick);
        await _rig.OpenedAsync(2);

        Assert.Multiple(() =>
        {
            Assert.That((waiting is not null, triesOneTickShort, first.IsDisposed), Is.EqualTo((true, 1, true)));
            Assert.That(_rig.Journal.Notes.Single(),
                Has.Property("Cause").EqualTo(PresenceCause.RadarLinkLost)
                    .And.Property("Failure").TypeOf<IOException>());
        });
    }

    /// <summary>
    /// The far end closing the link is a lost link with no failure behind it, opened again the same way.
    /// </summary>
    [Test]
    public async Task AFarEndClose_IsALostLink_WithNoFailure()
    {
        _rig.Start();
        var first = await _rig.OpenedAsync(1);

        first.Close();
        var waited = await _rig.WaitsAsync(FirstDelay);
        await _rig.OpenedAsync(2);

        Assert.That((waited, first.IsDisposed, _rig.Journal.Notes.Single()),
            Is.EqualTo((true, true, new PresenceNote(DevicePart.Radar, PresenceCause.RadarLinkLost))));
    }

    /// <summary>
    /// Each failed open waits twice the last, up to the longest, and a link that carried a frame sends the next wait
    /// back to the first; every loss is noted.
    /// </summary>
    [Test]
    public async Task TheWaits_DoubleToTheLongest_AndGoBackToTheFirstAfterAFrame()
    {
        for (var failing = 0; failing < 4; failing++)
            _rig.Port.FailNextOpen();
        _rig.Start();

        var waits = new List<bool>();
        foreach (var delay in new[] { FirstDelay, FirstDelay * 2, LongestDelay, LongestDelay })
            waits.Add(await _rig.WaitsAsync(delay));
        var link = await _rig.OpenedAsync(1);
        link.Send(PretendRadarFrames.Of(Nobody));
        link.FailRead();
        waits.Add(await _rig.WaitsAsync(FirstDelay));
        await _rig.OpenedAsync(2);

        Assert.That((waits, _rig.Port.Tries, _rig.Journal.Causes.Count(cause => cause == PresenceCause.RadarLinkLost)),
            Is.EqualTo((new[] { true, true, true, true, true }, 6, 5)));
    }

    /// <summary>
    /// A link that brings no bytes for its silence bound is closed and noted lost with a timeout behind it, and a
    /// fresh one is opened after the first delay.
    /// </summary>
    [Test]
    public async Task ASilentLink_IsClosedAtItsBound_AndOpenedAgain()
    {
        _rig.Start();
        var first = await _rig.OpenedAsync(1);
        var silence = await _rig.Clock.OneShotMadeAsync(0, SilenceBound, LightsBench.Wait);

        _rig.Clock.Advance(SilenceBound);
        await LightsBench.EventuallyAsync(() => _rig.Journal.Notes.Count == 1);
        var waited = await _rig.WaitsAsync(FirstDelay);
        await _rig.OpenedAsync(2);

        Assert.Multiple(() =>
        {
            Assert.That((silence is not null, first.IsDisposed, waited), Is.EqualTo((true, true, true)));
            Assert.That(_rig.Journal.Notes.Single(),
                Has.Property("Cause").EqualTo(PresenceCause.RadarLinkLost)
                    .And.Property("Failure").TypeOf<TimeoutException>());
        });
    }

    /// <summary>Bytes that come start the silence bound again, so a link that speaks just in time stays open.</summary>
    [Test]
    public async Task BytesInTime_StartTheSilenceBoundAgain()
    {
        _rig.Start();
        var link = await _rig.OpenedAsync(1);
        await _rig.Clock.OneShotMadeAsync(0, SilenceBound, LightsBench.Wait);

        _rig.Clock.Advance(SilenceBound - TimeSpan.FromSeconds(1));
        _rig.SendNobody(link, 3);
        await LightsBench.EventuallyAsync(() => _rig.Journal.Causes.Contains(PresenceCause.RadarRecovered));
        _rig.Clock.Advance(TimeSpan.FromSeconds(1) + Tick);
        await Task.Delay(TimeSpan.FromMilliseconds(50));

        Assert.That((link.IsDisposed, _rig.Port.Tries, _rig.Journal.Causes),
            Is.EqualTo((false, 1, new[] { PresenceCause.RadarRecovered })));
    }

    /// <summary>The stop ends a read that is waiting, closes its link, and notes nothing.</summary>
    [Test]
    public async Task TheStop_EndsAWaitingRead_ClosesTheLink_AndNotesNothing()
    {
        _rig.Start();
        var link = await _rig.OpenedAsync(1);
        await link.Waiting.WaitAsync(LightsBench.Wait);

        await _rig.Stopping.CancelAsync();
        var ended = await _rig.EndedAsync();

        Assert.That((ended, link.IsDisposed, _rig.Journal.Notes.Count), Is.EqualTo((true, true, 0)));
    }

    /// <summary>
    /// A read that ignores its token is ended by the stop closing its link, and the failure that close gives is the
    /// stop, never a lost link.
    /// </summary>
    [Test]
    public async Task TheStop_EndsAReadThatIgnoresItsToken_ByClosingTheLink()
    {
        _rig.Start();
        var link = await _rig.OpenedAsync(1);
        link.IgnoreCancellation();
        await link.Waiting.WaitAsync(LightsBench.Wait);

        await _rig.Stopping.CancelAsync();
        var ended = await _rig.EndedAsync();

        Assert.That(
            (ended, link.IsDisposed, _rig.Journal.Causes.Contains(PresenceCause.RadarLinkLost), _rig.Port.Tries),
            Is.EqualTo((true, true, false, 1)));
    }

    /// <summary>The stop during the wait after a loss ends the reader without another open.</summary>
    [Test]
    public async Task TheStop_DuringTheWait_EndsWithoutOpeningAgain()
    {
        _rig.Start();
        var link = await _rig.OpenedAsync(1);
        link.FailRead();
        var waiting = await _rig.Clock.OneShotMadeAsync(0, FirstDelay, LightsBench.Wait);

        await _rig.Stopping.CancelAsync();
        var ended = await _rig.EndedAsync();

        Assert.That((waiting is not null, ended, _rig.Port.Tries, _rig.Journal.Causes),
            Is.EqualTo((true, true, 1, new[] { PresenceCause.RadarLinkLost })));
    }

    /// <summary>A journal that throws never ends the reader: the lost link is still opened again.</summary>
    [Test]
    public async Task AJournalThatThrows_NeverEndsTheReader()
    {
        _rig.Journal.Break();
        _rig.Start();
        var first = await _rig.OpenedAsync(1);

        first.FailRead();
        var waited = await _rig.WaitsAsync(FirstDelay);
        await _rig.OpenedAsync(2);

        Assert.That((waited, _rig.Port.Tries), Is.EqualTo((true, 2)));
    }

    /// <summary>
    /// The reader over the pretend port, on the bench's clock, with three good frames to recover, five refused to
    /// fault, and waits of one second doubling to four.
    /// </summary>
    private sealed class Rig
    {
        private static readonly PresenceLimits Limits = new(TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(10),
            TimeSpan.FromSeconds(30), 3, TimeSpan.FromHours(24), TimeSpan.FromSeconds(2), 5, 3,
            TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(5), FirstDelay, LongestDelay, TimeSpan.FromSeconds(2),
            SilenceBound, TimeSpan.FromSeconds(2));

        private Task _running = Task.CompletedTask;
        private int _waitsPassed;

        /// <summary>A reader not yet started.</summary>
        public Rig() => Watch = new RadarWatch(Limits, Clock);

        /// <summary>The bench's clock, which only the test moves.</summary>
        public BenchClock Clock { get; } = new(new DateTimeOffset(2026, 12, 21, 22, 0, 0, TimeSpan.Zero));

        /// <summary>The pretend radar's port.</summary>
        public PretendRadarPort Port { get; } = new();

        /// <summary>Every note the reader sent.</summary>
        public RecordingPresenceJournal Journal { get; } = new();

        /// <summary>The watch the reader feeds.</summary>
        public RadarWatch Watch { get; }

        /// <summary>The driver's stop, which ends the reader.</summary>
        public CancellationTokenSource Stopping { get; } = new();

        /// <summary>Starts the reader on its own thread.</summary>
        public void Start()
        {
            var loop = new RadarReaderLoop(Port, Watch, Limits, Journal, Clock);
            _running = Task.Run(() => loop.RunAsync(Stopping.Token));
        }

        /// <summary>The link the port gave at that open, asserted to come in time.</summary>
        public async Task<PretendRadarConnection> OpenedAsync(int number)
        {
            var opened = Port.OpenedAsync(number);
            await Task.WhenAny(opened, Task.Delay(LightsBench.Wait));
            Assert.That(opened.IsCompleted, Is.True);
            return await opened;
        }

        /// <summary>Sends that many frames with nobody there.</summary>
        public void SendNobody(PretendRadarConnection link, int count)
        {
            for (var sent = 0; sent < count; sent++)
                link.Send(PretendRadarFrames.Of(Nobody));
        }

        /// <summary>
        /// Whether the reader began a wait of that length since the last one it was moved past, moving the clock past
        /// it if so.
        /// </summary>
        public async Task<bool> WaitsAsync(TimeSpan delay)
        {
            if (await Clock.OneShotMadeAsync(_waitsPassed, delay, LightsBench.Wait) is null) return false;

            // The reader makes no other wait until this one ends, so every wait made so far is behind it.
            _waitsPassed = Clock.OneShotTimersMade;
            Clock.Advance(delay);
            return true;
        }

        /// <summary>Whether the reader has ended, quietly, in time.</summary>
        public async Task<bool> EndedAsync()
        {
            await Task.WhenAny(_running, Task.Delay(LightsBench.Wait));
            return _running.IsCompletedSuccessfully;
        }

        /// <summary>Stops the reader and waits for it, at most a while.</summary>
        public async Task StopAsync()
        {
            await Stopping.CancelAsync();
            await Task.WhenAny(_running, Task.Delay(LightsBench.Wait));
            Stopping.Dispose();
        }
    }
}
