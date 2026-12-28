using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Camera.Pace;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Clocks;
using Nagwag.Devices.Service.Tests.Control.Events;

namespace Nagwag.Devices.Service.Tests.Camera.Pace;

/// <summary>
/// The callers' pace by itself, over a camera that says how warm it is and the sensors' readings as a test gives them,
/// on a clock that moves only when a test moves it.
/// </summary>
public sealed class CallersPaceTests
{
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>How long real time is given for something the test has already decided to happen.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private SteppedClock _clock = null!;
    private ShownWarmth _camera = null!;
    private CallersPace _pace = null!;
    private MovementSigns _signs = null!;

    /// <summary>A slowed camera, whose callers have had no picture yet, and sensors that noticed nothing yet.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new SteppedClock();
        _camera = new ShownWarmth(WarmthStage.Slowed);
        _pace = new CallersPace(_camera, _clock);
        _signs = new MovementSigns(_pace, _clock);
    }

    /// <summary>
    /// While nothing moves, a caller waits a minute from the end of the last caller's picture, to the tick, whatever
    /// anybody does to the time of day.
    /// </summary>
    [Test]
    public async Task NothingMoves_CallersWaitAMinute_ByTheSteadyClock()
    {
        var before = await _pace.FindWaitAsync();
        _pace.NoteStillEnded();
        _clock.Advance(Minute - Tick);
        _clock.Jump(TimeSpan.FromHours(-3));
        var atTheEnd = await _pace.FindWaitAsync();
        _clock.Advance(Tick);

        Assert.That(before, Is.Null);
        Assert.That((atTheEnd?.PaceInSeconds, atTheEnd?.SecondsLeft), Is.EqualTo(((int?)60, (int?)1)));
        Assert.That(await _pace.FindWaitAsync(), Is.Null);
    }

    /// <summary>
    /// A movement holds the minute off for ten minutes, and exactly ten is over. The camera's own rest is told as it is
    /// once the minute has passed, beside the pace that holds then.
    /// </summary>
    [Test]
    public async Task TenMinutesAfterAMovement_TheMinuteHoldsAgain()
    {
        _pace.Quicken();
        _clock.Advance(10 * Minute - Tick);
        _pace.NoteStillEnded();
        var just = await _pace.FindWaitAsync();
        _clock.Advance(Tick);
        var over = await _pace.FindWaitAsync();
        _clock.Advance(Minute);

        Assert.That(just, Is.Null);
        Assert.That(over, Is.EqualTo(new CallersWait(Minute - Tick, Minute)));
        Assert.That(_pace.WaitOf(4 * Second), Is.EqualTo(new CallersWait(4 * Second, Minute)));
    }

    /// <summary>
    /// A photo ends 5 seconds before the ten minutes do, and somebody asks 2 seconds later. When the camera rests past
    /// the ten minutes, they hear what is left of the minute, since that holds when its own rest is over.
    /// </summary>
    [TestCase(2, 2, 10)]
    [TestCase(3, 58, 60)]
    [TestCase(8, 58, 60)]
    public void ARestThatOutlastsTheTenMinutes_IsToldAsTheMinute(int restLeft, int secondsLeft, int pace)
    {
        _pace.Quicken();
        _clock.Advance(10 * Minute - 5 * Second);
        _pace.NoteStillEnded();
        _clock.Advance(2 * Second);

        var wait = _pace.WaitOf(restLeft * Second);

        Assert.That((wait.SecondsLeft, wait.PaceInSeconds), Is.EqualTo((secondsLeft, pace)));
    }

    /// <summary>
    /// One sensor goes on noticing something, and every nine minutes for an hour the other does too. Each time counts,
    /// so nobody is ever held for a minute.
    /// </summary>
    [Test]
    public async Task BothNoticeEveryNineMinutesForAnHour_NobodyIsEverHeldForAMinute([Values] bool isTheRadarOn)
    {
        List<int> held = [];
        for (int second = 0; second < 3600; second++)
        {
            var isBoth = second % (9 * 60) == 0;
            Read(byRadar: isTheRadarOn || isBoth, byHeat: !isTheRadarOn || isBoth);
            if (second % 60 == 0) _pace.NoteStillEnded();
            if (await _pace.FindWaitAsync() is not null) held.Add(second);
            _clock.Advance(Second);
        }

        Assert.That(held, Is.Empty);
    }

    /// <summary>
    /// Both noticed somebody, who then stands still for half an hour. The radar goes on seeing them, so whoever looks
    /// again is never held for a minute, and the minute is back ten minutes after they have gone.
    /// </summary>
    [Test]
    public async Task SomebodyBothNoticed_WhoStandsStill_IsNeverAMinuteAway()
    {
        Read(byRadar: true, byHeat: true);
        ReadFor(30 * Minute, byRadar: true, byHeat: false);
        _pace.NoteStillEnded();
        var whileThere = await _pace.FindWaitAsync();
        ReadFor(10 * Minute, byRadar: false, byHeat: false);
        _pace.NoteStillEnded();

        Assert.That(whileThere, Is.Null);
        Assert.That(await _pace.FindWaitAsync(), Is.Not.Null);
    }

    /// <summary>
    /// One sensor that says yes for hours may be a loose wire. It begins a movement once, and after ten minutes callers
    /// wait their minute, though both had noticed somebody before a quiet while, or the motion sensor goes on alone.
    /// </summary>
    [Test]
    public async Task OneSensorAlone_ForLongerThanTenMinutes_HoldsTheMinuteOffNoMore([Values] bool isTheRadar)
    {
        Read(byRadar: true, byHeat: true);
        if (isTheRadar) ReadFor(11 * Second, byRadar: false, byHeat: false);

        ReadFor(9 * Minute, isTheRadar, !isTheRadar);
        _pace.NoteStillEnded();
        var early = await _pace.FindWaitAsync();
        ReadFor(2 * Minute, isTheRadar, !isTheRadar);
        _pace.NoteStillEnded();

        Assert.That(early, Is.Null);
        Assert.That(await _pace.FindWaitAsync(), Is.Not.Null);
    }

    /// <summary>A camera that its heat doesn't slow has no pace for callers: stopped, its driver refuses.</summary>
    [TestCase(WarmthStage.Normal)]
    [TestCase(WarmthStage.Stopped)]
    public async Task ACameraThatIsntSlowed_HoldsNobodyBackHere(WarmthStage stage)
    {
        _camera.Stage = stage;
        _pace.NoteStillEnded();

        Assert.That(await _pace.FindWaitAsync(), Is.Null);
    }

    /// <summary>A camera that fails to say how warm it is holds nobody back here.</summary>
    [Test]
    public async Task ACameraThatCantSayHowWarmItIs_LetsTheCallerOnToItsDriver()
    {
        _camera.BeforeAnswering = () => throw new InvalidOperationException();
        _pace.NoteStillEnded();

        Assert.That(await _pace.FindWaitAsync(), Is.Null);
    }

    /// <summary>
    /// A camera that never says how warm it is keeps a caller a quarter of a second, and the next ones not at all. It
    /// is asked no second time while it owes the first answer.
    /// </summary>
    [Test]
    public async Task ACameraThatNeverAnswers_KeepsOneCallerAQuarterOfASecond()
    {
        using var answers = new ManualResetEventSlim();
        _camera.BeforeAnswering = () => answers.Wait(TimeSpan.FromMinutes(1));
        _pace.NoteStillEnded();
        var first = _pace.FindWaitAsync();
        Assert.That(() => _camera.Asked, Is.EqualTo(1).After(5000, 10));
        bool wasLetInAtOnce = first.IsCompleted;

        _clock.Advance(TimeSpan.FromMilliseconds(250));
        var waited = await first.WaitAsync(Patience);
        var next = await _pace.FindWaitAsync().WaitAsync(Patience);
        int asked = _camera.Asked;
        answers.Set();

        Assert.That(wasLetInAtOnce, Is.False);
        Assert.That((waited, next, asked), Is.EqualTo(((CallersWait?)null, (CallersWait?)null, 1)));
    }

    /// <summary>A movement that begins while the camera says how warm it is lets the caller through.</summary>
    [Test]
    public async Task AMovementThatBeginsAsTheCallerAsks_LetsThemThrough()
    {
        _camera.BeforeAnswering = _pace.Quicken;
        _pace.NoteStillEnded();

        Assert.That(await _pace.FindWaitAsync(), Is.Null);
    }

    /// <summary>The pace hears of an event before anybody can read of it on the health page.</summary>
    [Test]
    public void AnEventQuickensThePace_BeforeTheHealthPageShowsIt()
    {
        LedgerDrive? drive = null;
        List<bool> wasShown = [];
        var clock = new WatchedClock(() => wasShown.Add(drive?.Newest is not null));
        drive = new LedgerDrive(pace: new CallersPace(_camera, clock));
        using (drive)
        {
            drive.Feed(StateInput.PartsReady(afterFirstCheck: true));
            drive.Wake();

            Assert.That(drive.Newest, Is.Not.Null);
            Assert.That(wasShown, Is.EqualTo(new[] { false }));
        }
    }

    /// <summary>Reads the sensors every second for this long, each time the same.</summary>
    private void ReadFor(TimeSpan time, bool byRadar, bool byHeat)
    {
        for (var passed = TimeSpan.Zero; passed < time; passed += Second)
        {
            _clock.Advance(Second);
            Read(byRadar, byHeat);
        }
    }

    /// <summary>Reads the sensors once.</summary>
    private void Read(bool byRadar, bool byHeat) => _signs.Read(ReplyOf(byRadar, byHeat));

    /// <summary>A reading in which each sensor noticed something or didn't.</summary>
    private static PresenceReply ReplyOf(bool byRadar, bool byHeat) =>
        new(new RadarReading(byRadar, byRadar ? 4 : 0), new HeatReading(byHeat), [], [], []);

    /// <summary>A clock that says each time somebody takes the steady time.</summary>
    private sealed class WatchedClock(Action whenAsked) : TimeProvider
    {
        /// <inheritdoc />
        public override long GetTimestamp()
        {
            whenAsked();
            return base.GetTimestamp();
        }
    }
}
