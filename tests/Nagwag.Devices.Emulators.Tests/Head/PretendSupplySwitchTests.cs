using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Emulators.Tests.Head;

/// <summary>
/// The pretend switch is closed by its edges, and opens by itself once they stop. A motor behind it has only the power
/// it gives.
/// </summary>
public sealed class PretendSupplySwitchTests
{
    /// <summary>How far the pretend motor turns in a millisecond, at 60 degrees in 0.13 s.</summary>
    private const double DegreesPerMillisecond = 60 / 130.0;

    private static readonly TimeSpan OpensAfter = TimeSpan.FromSeconds(0.6);

    private FakeTimeProvider _clock = null!;
    private PretendSupplySwitch _switch = null!;

    /// <summary>A new switch, on a clock that begins at zero as a board's does when it starts.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider(DateTimeOffset.MinValue);
        _switch = new PretendSupplySwitch(_clock, OpensAfter);
    }

    /// <summary>Nothing has told a new switch to close, so it is open however little time has gone by.</summary>
    [Test]
    public void ANewSwitch_IsOpen()
    {
        Assert.That(_switch.IsClosed, Is.False);
        Assert.That((_switch.Edges, _switch.LongestGap), Is.EqualTo((0, TimeSpan.Zero)));
    }

    /// <summary>
    /// An edge closes it, and it stays closed until its whole time has gone by without another. The next edge closes it
    /// again.
    /// </summary>
    [Test]
    public void AnEdge_KeepsItClosed_ForItsWholeTime()
    {
        _switch.MakeEdge();
        _clock.Advance(OpensAfter / 2);
        _switch.MakeEdge();

        _clock.Advance(OpensAfter - TimeSpan.FromMilliseconds(1));
        Assert.That(_switch.IsClosed, Is.True, "just before its time");
        _clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.That(_switch.IsClosed, Is.False, "at its time");

        _switch.MakeEdge();
        Assert.That(_switch.IsClosed, Is.True, "after one more edge");
    }

    /// <summary>
    /// It counts its edges and keeps the longest time between two, which neither a shorter one after it nor the time
    /// since the last edge changes.
    /// </summary>
    [Test]
    public void ItCountsItsEdges_AndKeepsTheLongestGap()
    {
        _clock.Advance(TimeSpan.FromSeconds(5));
        foreach (int gap in (int[])[50, 80, 50])
        {
            _switch.MakeEdge();
            _clock.Advance(TimeSpan.FromMilliseconds(gap));
        }

        _switch.MakeEdge();
        _clock.Advance(TimeSpan.FromSeconds(5));

        Assert.That(_switch.Edges, Is.EqualTo(4));
        Assert.That(_switch.LongestGap, Is.EqualTo(TimeSpan.FromMilliseconds(80)));
    }

    /// <summary>
    /// An edge that fails never came down the line, so the switch opens as if nobody had tried. The next one works.
    /// </summary>
    [Test]
    public void AnEdgeThatFails_NeitherCountsNorKeepsItClosed()
    {
        _switch.MakeEdge();
        _clock.Advance(OpensAfter / 2);

        _switch.FailTheNextEdge();
        Assert.That(_switch.MakeEdge, Throws.InstanceOf<IOException>());
        Assert.That(_switch.Edges, Is.EqualTo(1), "after the failed one");
        _clock.Advance(OpensAfter / 2);
        Assert.That(_switch.IsClosed, Is.False, "at the first one's time");

        _switch.MakeEdge();
        Assert.That((_switch.Edges, _switch.IsClosed), Is.EqualTo((2, true)), "after the next");
    }

    /// <summary>
    /// What a test runs inside an edge's call runs in each one, on the side of the edge it asked for, until it is taken
    /// away. The edge comes at the time it is by then.
    /// </summary>
    [Test]
    public void WhatATestRunsInsideAnEdgesCall_RunsOnItsOwnSideOfTheEdge()
    {
        var seen = new List<(string Side, int Edges)>();
        _switch.RunBeforeEachEdge(() =>
        {
            seen.Add(("before", _switch.Edges));
            _clock.Advance(OpensAfter);
        });
        _switch.RunAfterEachEdge(() => seen.Add(("after", _switch.Edges)));

        _switch.MakeEdge();
        Assert.That(_switch.IsClosed, Is.True, "counted from the edge, not from the call");
        _switch.MakeEdge();
        _switch.RunBeforeEachEdge(null);
        _switch.RunAfterEachEdge(null);
        _switch.MakeEdge();

        Assert.That(seen, Is.EqualTo(new[] { ("before", 0), ("after", 1), ("before", 1), ("after", 2) }));
    }

    /// <summary>The sense sees the power for as long as the switch is closed, and no longer.</summary>
    [Test]
    public void TheSense_SeesThePower_WhileItIsClosed()
    {
        Assert.That(_switch.IsPowerOn(), Is.False, "before its first edge");

        _switch.MakeEdge();
        Assert.That(_switch.IsPowerOn(), Is.True, "after an edge");

        _clock.Advance(OpensAfter);
        Assert.That(_switch.IsPowerOn(), Is.False, "once it has opened");
    }

    /// <summary>
    /// A switch that is slow to close gives no power until its time has gone by, counted from the edge that found it
    /// open and not from the ones after it. It is as slow the next time, and still opens at its own time.
    /// </summary>
    [Test]
    public void ASlowSwitch_ClosesItsWholeTimeAfterTheEdgeThatFoundItOpen()
    {
        var slow = new PretendSupplySwitch(_clock, OpensAfter, closesAfter: TimeSpan.FromSeconds(0.15));

        foreach (string when in (string[])["the first time", "the next time"])
        {
            Assert.That(PowerAtEachOf(edges: 4), Is.EqualTo(new[] { false, false, false, true }), when);

            // The last of the four edges came 50 ms ago.
            _clock.Advance(OpensAfter - TimeSpan.FromMilliseconds(51));
            Assert.That(slow.IsPowerOn(), Is.True, $"{when}, just before it opens");
            _clock.Advance(TimeSpan.FromMilliseconds(1));
            Assert.That(slow.IsPowerOn(), Is.False, $"{when}, as it opens");
        }

        return;

        bool[] PowerAtEachOf(int edges) =>
        [
            .. Enumerable.Range(0, edges).Select(_ =>
            {
                slow.MakeEdge();
                bool isOn = slow.IsPowerOn();
                _clock.Advance(TimeSpan.FromMilliseconds(50));
                return isOn;
            })
        ];
    }

    /// <summary>
    /// Stuck open, it gives no power whatever edges come, though it counts them. Mended, it is closed if they still do,
    /// and otherwise waits for the next one.
    /// </summary>
    [TestCase(0, true)]
    [TestCase(600, false)]
    public void StuckOpen_NoEdgeClosesIt_UntilItIsMended(int millisecondsSinceTheLastEdge, bool isClosed)
    {
        _switch.MakeEdge();

        _switch.StickOpen();
        Assert.That(_switch.IsPowerOn(), Is.False, "as it sticks");
        _switch.MakeEdge();
        Assert.That((_switch.IsPowerOn(), _switch.Edges), Is.EqualTo((false, 2)), "after one more edge");

        _clock.Advance(TimeSpan.FromMilliseconds(millisecondsSinceTheLastEdge));
        _switch.Mend();
        Assert.That(_switch.IsPowerOn(), Is.EqualTo(isClosed), "mended");

        _switch.MakeEdge();
        Assert.That(_switch.IsPowerOn(), Is.True, "at the next edge");
    }

    /// <summary>
    /// Stuck closed, it gives the power with no edge at all. Mended, it opens at once if its last edge is too long ago,
    /// and otherwise at that edge's time.
    /// </summary>
    [Test]
    public void StuckClosed_ItNeverOpens_UntilItIsMended()
    {
        _switch.StickClosed();
        _clock.Advance(OpensAfter * 5);
        Assert.That(_switch.IsPowerOn(), Is.True, "with no edge");
        _switch.Mend();
        Assert.That(_switch.IsPowerOn(), Is.False, "mended, with no edge");

        _switch.StickClosed();
        _switch.MakeEdge();
        _clock.Advance(OpensAfter / 2);
        _switch.Mend();
        Assert.That(_switch.IsPowerOn(), Is.True, "mended soon after an edge");
        _clock.Advance(OpensAfter / 2);
        Assert.That(_switch.IsPowerOn(), Is.False, "at that edge's time");
    }

    /// <summary>A look that fails says nothing of the power, and the next one works.</summary>
    [Test]
    public void ALookThatFails_Throws_AndTheNextOneWorks()
    {
        _switch.MakeEdge();

        _switch.FailTheNextLook();
        Assert.That(() => _switch.IsPowerOn(), Throws.InstanceOf<IOException>());

        Assert.That(_switch.IsPowerOn(), Is.True);
    }

    /// <summary>
    /// A misread look says the opposite of what is true, with the switch closed and with it open, and the next one is
    /// right again. The switch itself stays as it was.
    /// </summary>
    [Test]
    public void AMisreadLook_SaysTheOpposite_AndTheNextOneIsRight([Values] bool isClosed)
    {
        if (isClosed) _switch.MakeEdge();

        _switch.MisreadTheNextLook();
        Assert.That(_switch.IsClosed, Is.EqualTo(isClosed), "the switch itself");
        Assert.That(_switch.IsPowerOn(), Is.EqualTo(!isClosed), "the misread look");

        Assert.That(_switch.IsPowerOn(), Is.EqualTo(isClosed), "the look after it");
    }

    /// <summary>
    /// A look that hangs keeps its caller until the test lets it go, and then says what is true by that time. A test
    /// can still ask the switch anything meanwhile, and the look after it doesn't hang.
    /// </summary>
    [Test]
    public void ALookThatHangs_KeepsItsCaller_AndThenSaysWhatIsTrueByThen()
    {
        _switch.MakeEdge();
        var hung = _switch.HangLook();

        var look = Task.Run(_switch.IsPowerOn);
        Assert.That(() => hung.Reached.IsCompleted, Is.True.After(10).Seconds.PollEvery(1).MilliSeconds, "it is in");
        Assert.That(_switch.IsClosed, Is.True, "asked beside it");
        _clock.Advance(OpensAfter);
        Assert.That(look.IsCompleted, Is.False, "before it is let go");

        hung.LetGo();
        Assert.That(() => look.IsCompleted, Is.True.After(10).Seconds.PollEvery(1).MilliSeconds, "let go");
        Assert.That(look.Result, Is.False, "the switch has opened by then");

        _switch.MakeEdge();
        Assert.That(_switch.IsPowerOn(), Is.True, "the look after it");
    }

    /// <summary>
    /// A motor behind the switch turns only while it has power. One look long after the switch has opened finds it
    /// where it had come to by then, and once the power is back it turns on from there.
    /// </summary>
    [Test]
    public void AMotorBehindIt_TurnsOnlyWhileItHasPower()
    {
        var motor = BehindTheSwitch();
        motor.SendPulse(MotorCalibration.Provisional.PulseAt(30));
        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.That(motor.Degrees, Is.Zero, "with no power yet");

        _switch.MakeEdge();
        _clock.Advance(OpensAfter - TimeSpan.FromMilliseconds(20));
        motor.SendPulse(MotorCalibration.Provisional.PulseAt(0));
        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.That(motor.Degrees, Is.EqualTo(30 - 20 * DegreesPerMillisecond).Within(0.001), "20 ms of power left");

        _switch.MakeEdge();
        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.That(motor.Degrees, Is.Zero.Within(0.001), "with its power back");
    }

    /// <summary>
    /// With no power a motor is as limp as one with no pulse, so one that sags does so whatever its pulse asks.
    /// </summary>
    [Test]
    public void AMotorWithNoPower_SagsThoughItHasItsPulse()
    {
        var motor = BehindTheSwitch();
        motor.SagWhenLimpBy(10);
        motor.SendPulse(MotorCalibration.Provisional.PulseAt(0));

        _clock.Advance(TimeSpan.FromSeconds(1));

        Assert.That(motor.Degrees, Is.EqualTo(10).Within(0.001));
    }

    /// <summary>
    /// With no power a motor's wire reads near 0 V. It goes on reading that for its own time after each closing, and
    /// only then says where the motor stands.
    /// </summary>
    [Test]
    public async Task AMotorsWire_ReadsNearZero_UntilItsPowerHasBeenBackAWhile()
    {
        var motor = BehindTheSwitch(wireWakesAfter: TimeSpan.FromSeconds(0.3));

        foreach (string when in (string[])["the first time", "the next time"])
        {
            Assert.That(await VoltsAsync(motor), Is.EqualTo(0.02), $"{when}, with no power");

            _switch.MakeEdge();
            _clock.Advance(TimeSpan.FromMilliseconds(299));
            Assert.That(await VoltsAsync(motor), Is.EqualTo(0.02), $"{when}, just before it wakes");
            _clock.Advance(TimeSpan.FromMilliseconds(1));
            Assert.That(await VoltsAsync(motor), Is.EqualTo(1.65).Within(0.001), $"{when}, awake");

            _clock.Advance(OpensAfter);
        }
    }

    /// <summary>A broken wire stays broken without power, and a misread keeps for the first true reading.</summary>
    [Test]
    public async Task WithNoPower_ABrokenWireIsStillBroken()
    {
        var motor = BehindTheSwitch();

        motor.StickWireAt(3.41);
        Assert.That(await VoltsAsync(motor), Is.EqualTo(3.41), "stuck");
        motor.FailReads();
        Assert.That(() => VoltsAsync(motor), Throws.InstanceOf<IOException>(), "unreadable");
        motor.Mend();
        motor.MisreadOnceAs(90);
        Assert.That(await VoltsAsync(motor), Is.EqualTo(0.02), "mended");

        _switch.MakeEdge();
        Assert.That(await VoltsAsync(motor), Is.EqualTo(3.3).Within(0.001), "misread once it has power");
    }

    /// <summary>A bare motor at home, behind the switch.</summary>
    private PretendServo BehindTheSwitch(TimeSpan wireWakesAfter = default)
    {
        var motor = new PretendServo(_clock, MotorCalibration.Provisional, restDegrees: 0);
        motor.TakePowerFrom(_switch, wireWakesAfter);

        return motor;
    }

    /// <summary>What the motor's wire reads now.</summary>
    private static Task<double> VoltsAsync(PretendServo motor) => motor.ReadVoltsAsync(CancellationToken.None);
}
