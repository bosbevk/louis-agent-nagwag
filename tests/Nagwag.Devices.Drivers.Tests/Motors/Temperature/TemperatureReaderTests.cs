using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;
using Nagwag.Devices.Drivers.Motors.Temperature;
using Nagwag.Devices.Drivers.Tests.Motors.Hardware;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors.Temperature;

/// <summary>
/// The motors' warmth is read round after round, one probe at a time, and a motor is cool only by a fresh round in
/// which both probes answered.
/// </summary>
public sealed class TemperatureReaderTests
{
    private static readonly HeadLimits Limits = HeadLimits.Provisional;
    private static readonly WarmthPair BothCool = new(null, null);
    private static readonly WarmthPair PanTooWarm = new(PartReason.Overheated, null);

    private FakeTimeProvider _clock = null!;
    private PretendTemperatureProbe _pan = null!;
    private PretendTemperatureProbe _tilt = null!;
    private TemperatureReader _reader = null!;
    private CancellationTokenSource _stopping = null!;
    private List<HungCall> _hung = null!;

    /// <summary>A reader over two probes at room temperature, which hasn't started.</summary>
    [SetUp]
    public void FitTheProbes()
    {
        _clock = new FakeTimeProvider();
        _pan = new PretendTemperatureProbe();
        _tilt = new PretendTemperatureProbe();
        _reader = new TemperatureReader(_pan, _tilt, Limits, _clock);
        _stopping = new CancellationTokenSource();
        _hung = [];
    }

    /// <summary>Ends the reader, and lets go of every read that still hangs.</summary>
    [TearDown]
    public void LetTheProbesGo()
    {
        _stopping.Cancel();
        foreach (var hung in _hung) hung.LetGo();
        _stopping.Dispose();
    }

    /// <summary>Both probes are read at the start, and again each time the period is over, not sooner.</summary>
    [Test]
    public async Task BothProbes_AreReadAtOnce_AndThenEveryPeriod()
    {
        await StartAsync();
        Assert.That(StartedReads(), Is.EqualTo((1, 1)), "at the start");

        _clock.Advance(Limits.SampleReadPeriod - TimeSpan.FromTicks(1));
        await Task.Delay(50);
        Assert.That(StartedReads(), Is.EqualTo((1, 1)), "just before the period is over");

        int rounds = _reader.RoundsEnded;
        _clock.Advance(TimeSpan.FromTicks(1));
        await RoundHasEndedAsync(rounds);
        Assert.That(StartedReads(), Is.EqualTo((2, 2)), "a period later");
    }

    /// <summary>At its limit exactly a motor is too warm, and one step of the probe below it, it is cool.</summary>
    [TestCase(44.9375, null)]
    [TestCase(45, PartReason.Overheated)]
    [TestCase(55, PartReason.Overheated)]
    public async Task AMotor_IsTooWarmFromItsLimitOn(double celsius, PartReason? reason)
    {
        _pan.Show(celsius);
        await StartAsync();
        Assert.That(_reader.Judge(), Is.EqualTo(new WarmthPair(reason, null)), "pan");

        _pan.Show(25);
        _tilt.Show(celsius);
        await NextRoundAsync();
        Assert.That(_reader.Judge(), Is.EqualTo(new WarmthPair(null, reason)), "tilt");
    }

    /// <summary>
    /// A probe that gives a fault stands against its own motor alone, as silent or as wrong, until it gives a
    /// temperature again.
    /// </summary>
    [TestCase(TemperatureFault.ProbeMissing, PartReason.NoResponse)]
    [TestCase(TemperatureFault.LineDead, PartReason.NoResponse)]
    [TestCase(TemperatureFault.CheckFailed, PartReason.BadReadings)]
    [TestCase(TemperatureFault.FixedBytesWrong, PartReason.BadReadings)]
    [TestCase(TemperatureFault.PowerOnValue, PartReason.BadReadings)]
    [TestCase(TemperatureFault.OutOfRange, PartReason.BadReadings)]
    public async Task AFault_IsItsOwnMotorsAlone(TemperatureFault fault, PartReason reason)
    {
        _tilt.Refuse(fault);
        await StartAsync();
        Assert.That(_reader.Judge(), Is.EqualTo(new WarmthPair(null, reason)));

        _tilt.Show(25);
        await NextRoundAsync();
        Assert.That(_reader.Judge(), Is.EqualTo(BothCool), "once it gives a temperature");
    }

    /// <summary>
    /// Neither motor is cool before a round in which both probes have answered, not even the one whose probe has.
    /// </summary>
    [Test]
    public async Task NoMotorIsCool_BeforeBothProbesHaveAnswered()
    {
        Assert.That(_reader.Judge(), Is.EqualTo(WarmthPair.Awaited), "before the start");

        var hung = HangNextReadOf(_tilt);
        _ = _reader.RunAsync(_stopping.Token);
        await ReachAsync(hung);
        Assert.That(_pan.AnsweredReads, Is.EqualTo(1));
        Assert.That(_reader.Judge(), Is.EqualTo(WarmthPair.Awaited), "with only pan's answer");

        hung.LetGo();
        await RoundHasEndedAsync(0);
        Assert.That(_reader.Judge(), Is.EqualTo(BothCool), "with both");
    }

    /// <summary>
    /// A first round is awaited for as long as a round would count, from the reader's start. From then on it is
    /// missing, and that is no longer the same answer.
    /// </summary>
    [Test]
    public async Task AFirstRound_IsAwaitedUntilTheStaleAge_AndMissingFromThen()
    {
        _clock.Advance(Limits.SampleStaleAge);
        var hung = HangNextReadOf(_pan);
        _ = _reader.RunAsync(_stopping.Token);
        await ReachAsync(hung);

        _clock.Advance(Limits.SampleStaleAge - TimeSpan.FromTicks(1));
        Assert.That(_reader.Judge(), Is.EqualTo(WarmthPair.Awaited).And.Not.EqualTo(WarmthPair.Unread),
            "one tick early");

        _clock.Advance(TimeSpan.FromTicks(1));
        Assert.That(_reader.Judge(), Is.EqualTo(WarmthPair.Unread), "at the stale age");
    }

    /// <summary>
    /// While a read hangs no other is started, on either probe. What it answers too late is never taken, and once it
    /// has come back the next round reads both again.
    /// </summary>
    [Test]
    public async Task WhileAReadHangs_NoOtherIsStarted()
    {
        await StartAsync();
        var hung = HangNextReadOf(_pan);
        _clock.Advance(Limits.SampleReadPeriod);
        await ReachAsync(hung);

        int rounds = _reader.RoundsEnded;
        _clock.Advance(Limits.SampleReadDeadline);
        await RoundHasEndedAsync(rounds);
        await NextRoundAsync();
        Assert.That(StartedReads(), Is.EqualTo((2, 1)), "with the next round over");

        _pan.Show(55);
        hung.LetGo();
        await ComesToRestAsync();
        Assert.That(_pan.AnsweredReads, Is.EqualTo(2), "the late answer");
        Assert.That(_reader.Judge(), Is.EqualTo(BothCool), "by the last whole round, for the late answer isn't taken");

        await NextRoundAsync();
        Assert.That(StartedReads(), Is.EqualTo((3, 2)), "once it has come back");
        Assert.That(_reader.Judge(), Is.EqualTo(PanTooWarm));
    }

    /// <summary>
    /// A round counts as old as its start, however long its reads took. Past the stale age neither motor is cool any
    /// more, though only one probe is silent.
    /// </summary>
    [Test]
    public async Task ARound_IsAsOldAsItsStart()
    {
        var slow = HangNextReadOf(_tilt);
        _ = _reader.RunAsync(_stopping.Token);
        await ReachAsync(slow);
        _clock.Advance(TimeSpan.FromSeconds(1.4));
        slow.LetGo();
        await RoundHasEndedAsync(0);

        HangNextReadOf(_pan);
        _clock.Advance(Limits.SampleStaleAge - TimeSpan.FromSeconds(1.4));
        Assert.That(_reader.Judge(), Is.EqualTo(BothCool), "at the stale age");

        _clock.Advance(TimeSpan.FromTicks(1));
        Assert.That(_reader.Judge(), Is.EqualTo(WarmthPair.Unread), "one tick past it");
    }

    /// <summary>
    /// Rounds in which every read is slow, but still in time, never leave the motors unread: each one follows the one
    /// before it straight away, and until it ends the last one still counts.
    /// </summary>
    [Test]
    public async Task SlowRounds_ThatAllAnswer_NeverGrowStale()
    {
        // The shortest stale age that such reads allow.
        var limits = HeadSamples.Limits(sampleStaleAge: Limits.SampleReadDeadline * 4 + TimeSpan.FromTicks(1));
        _reader = new TemperatureReader(_pan, _tilt, limits, _clock);
        var justInTime = limits.SampleReadDeadline - TimeSpan.FromTicks(1);

        var pan = HangNextReadOf(_pan);
        _ = _reader.RunAsync(_stopping.Token);

        for (int round = 1; round <= 3; round++)
        {
            // The first begins at once, and each later one as the one before it ends, with the clock standing still.
            await ReachAsync(pan);
            var tilt = HangNextReadOf(_tilt);
            _clock.Advance(justInTime);
            pan.LetGo();

            await ReachAsync(tilt);
            _clock.Advance(justInTime);
            if (round > 1) Assert.That(_reader.Judge(), Is.EqualTo(BothCool), $"just before round {round} ends");

            pan = HangNextReadOf(_pan);
            int rounds = _reader.RoundsEnded;
            tilt.LetGo();
            await RoundHasEndedAsync(rounds);
            Assert.That(_reader.Judge(), Is.EqualTo(BothCool), $"after round {round}");
        }
    }

    /// <summary>
    /// Pan's bad news counts as soon as it is there, though the tilt's probe hangs or throws after it. It counts no
    /// longer than the round it was added to, so past that round's stale age neither motor is known.
    /// </summary>
    [Test]
    public async Task AWarmAnswer_CountsAtOnce_ThoughTheOtherProbeIsSilent([Values] bool hangs)
    {
        await StartAsync();
        _pan.Show(45);
        var hung = hangs ? HangNextReadOf(_tilt) : null;
        if (!hangs) _tilt.FailReads();

        int rounds = _reader.RoundsEnded;
        _clock.Advance(Limits.SampleReadPeriod);
        await (hung is null ? RoundHasEndedAsync(rounds) : ReachAsync(hung));
        Assert.That(_reader.Judge(), Is.EqualTo(PanTooWarm), "at once");

        _clock.Advance(Limits.SampleStaleAge - Limits.SampleReadPeriod);
        Assert.That(_reader.Judge(), Is.EqualTo(PanTooWarm), "at the first round's stale age");
        _clock.Advance(TimeSpan.FromTicks(1));
        Assert.That(_reader.Judge(), Is.EqualTo(WarmthPair.Unread), "one tick past it");
    }

    /// <summary>
    /// A motor that was too warm is cool again only by a round in which both probes answered, not by its own probe
    /// alone.
    /// </summary>
    [Test]
    public async Task ACoolAnswer_CountsOnlyFromAWholeRound()
    {
        _pan.Show(45);
        await StartAsync();
        _pan.Show(25);
        var hung = HangNextReadOf(_tilt);

        int rounds = _reader.RoundsEnded;
        _clock.Advance(Limits.SampleReadPeriod);
        await ReachAsync(hung);
        Assert.That(_reader.Judge(), Is.EqualTo(PanTooWarm), "with only pan's answer");

        hung.LetGo();
        await RoundHasEndedAsync(rounds);
        Assert.That(_reader.Judge(), Is.EqualTo(BothCool), "with both");
    }

    /// <summary>A probe that throws, as none should, gives no round, and never ends the reader.</summary>
    [Test]
    public async Task AReadThatThrows_GivesNoRound_AndTheReaderGoesOn()
    {
        _tilt.FailReads();
        await StartAsync();
        Assert.That(_reader.Judge(), Is.EqualTo(WarmthPair.Awaited));

        _tilt.Show(25);
        await NextRoundAsync();
        Assert.That(_reader.Judge(), Is.EqualTo(BothCool), "once it answers again");
    }

    /// <summary>
    /// A stopped reader ends, and only once a read that hangs has come back, so whoever waits for it knows of that
    /// read.
    /// </summary>
    [Test]
    public async Task AStoppedReader_EndsOnlyOnceItsReadHasComeBack()
    {
        var hung = HangNextReadOf(_pan);
        var running = _reader.RunAsync(_stopping.Token);
        await ReachAsync(hung);

        await _stopping.CancelAsync();
        await HeadRig.StaysOpenAsync(running, "with its read hung");

        hung.LetGo();
        Assert.That(() => running.WaitAsync(HeadRig.Patience), Throws.Nothing);
        Assert.That(StartedReads(), Is.EqualTo((1, 0)), "with nothing read after the stop");
    }

    /// <summary>Starts the reader, and waits for its first round to end.</summary>
    private Task StartAsync()
    {
        _ = _reader.RunAsync(_stopping.Token);
        return RoundHasEndedAsync(0);
    }

    /// <summary>Moves the clock on by a period, and waits for the round it brings to end.</summary>
    private async Task NextRoundAsync()
    {
        await ComesToRestAsync();
        int rounds = _reader.RoundsEnded;
        _clock.Advance(Limits.SampleReadPeriod);
        await RoundHasEndedAsync(rounds);
    }

    /// <summary>Waits until the reader has ended more rounds than this.</summary>
    private async Task RoundHasEndedAsync(int ended)
    {
        await WaitUntilAsync(() => _reader.RoundsEnded > ended);
        Assert.That(_reader.RoundsEnded, Is.GreaterThan(ended), "The reader ended no round.");
    }

    /// <summary>Waits until the reader waits for its next round with no read out, or a probe's read hangs.</summary>
    private async Task ComesToRestAsync()
    {
        await WaitUntilAsync(IsAtRest);
        Assert.That(IsAtRest(), Is.True, "The reader never came to rest.");
        return;

        bool IsAtRest() => _reader.IsAtRest || _pan.IsHanging || _tilt.IsHanging;
    }

    /// <summary>Waits until the read that hangs is in.</summary>
    private static async Task ReachAsync(HungCall hung)
    {
        await Task.WhenAny(hung.Reached, Task.Delay(HeadRig.Patience));
        Assert.That(hung.Reached.IsCompleted, Is.True, "The read that hangs was never made.");
    }

    /// <summary>Waits in real time until this is so, or the patience is over.</summary>
    private static async Task WaitUntilAsync(Func<bool> isSo)
    {
        long since = TimeProvider.System.GetTimestamp();
        while (!isSo() && TimeProvider.System.GetElapsedTime(since) < HeadRig.Patience)
            await Task.Delay(1);
    }

    /// <summary>Makes this probe's next read hang, until the test lets it go or ends.</summary>
    private HungCall HangNextReadOf(PretendTemperatureProbe probe)
    {
        var hung = probe.HangRead();
        _hung.Add(hung);
        return hung;
    }

    /// <summary>How many reads each probe was asked for.</summary>
    private (int Pan, int Tilt) StartedReads() => (_pan.StartedReads, _tilt.StartedReads);
}
