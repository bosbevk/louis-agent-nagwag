using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Loop;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Motors.Protection;
using Nagwag.Devices.Drivers.Motors.Temperature;
using Nagwag.Devices.Drivers.Tests.Motors.Notes;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors.Loop;

/// <summary>
/// What a turn makes of one pass, with no loop: a caller who gives up just after its look must never get a hold that
/// nobody judged, and a head that may not turn any more ends it before anything is sent.
/// </summary>
public sealed class HeadTurnLookTests
{
    private static readonly HeadLimits Limits = HeadLimits.Provisional;

    private FakeTimeProvider _clock = null!;
    private PretendServo _pan = null!;
    private PretendServo _tilt = null!;
    private SteadyRun _run = null!;
    private HeadState _state = null!;
    private HeadPulses _pulses = null!;
    private readonly RecordingHeadJournal _journal = new();

    /// <summary>A steady head at home, with both motors cool. Each test makes its passes itself.</summary>
    [SetUp]
    public void SettleTheHead()
    {
        _clock = new FakeTimeProvider();
        _pan = new PretendServo(_clock, Limits.PanCalibration, 0);
        _tilt = new PretendServo(_clock, Limits.TiltCalibration, 0);
        _run = new SteadyRun(Limits, _clock);
        _state = new HeadState(Limits, _clock);
        _pulses = new HeadPulses(_pan, _tilt, _run, new StallWatch(Limits, _clock), _state, Limits);

        _pulses.StopBoth();
        for (int pass = 0; pass <= HeadRig.PassesToSettle; pass++) Read(0);
        _state.Settle(AimAngles.Home);
        _state.KeepWarmth(new WarmthPair(null, null));
    }

    /// <summary>
    /// A caller who gives up in the middle of a pass changes nothing in that pass. The next one says it is about to
    /// hold the head, and does.
    /// </summary>
    [Test]
    public void ACallerWhoGivesUpInTheMiddleOfAPass_IsHeardInTheNext()
    {
        using var givingUp = new CancellationTokenSource();
        var turn = TurnOf(givingUp.Token);
        turn.Look();
        turn.Carry();
        Assert.That(Writes(), Is.EqualTo((2, 2)), "as it begins");

        Read(5);
        turn.Look();
        givingUp.Cancel();
        Assert.That(turn.IsAboutToHold, Is.False, "in the pass it gave up in");
        turn.Carry();
        Assert.That(Writes(), Is.EqualTo((2, 2)), "in the pass it gave up in");

        Read(8);
        turn.Look();
        Assert.That(turn.IsAboutToHold, Is.True, "in the next");
        turn.Carry();
        Assert.That(Writes(), Is.EqualTo((3, 3)), "in the next");
    }

    /// <summary>
    /// A turn refused its pulses for a motor's warmth fails with that reason. Its note says whether the motor was too
    /// warm or nobody knew, and never that the turn missed its aim or ran out of time, which share those reasons.
    /// </summary>
    [TestCase(PartReason.Overheated, HeadFinding.TurnTooWarm)]
    [TestCase(PartReason.NoResponse, HeadFinding.TurnWarmthUnknown)]
    [TestCase(PartReason.BadReadings, HeadFinding.TurnWarmthUnknown)]
    public async Task ATurnRefusedForAMotorsWarmth_SaysSo_InACodeOfItsOwn(PartReason reason, HeadFinding finding)
    {
        var turn = TurnOf(CancellationToken.None);
        _state.KeepWarmth(new WarmthPair(reason, null));

        turn.Look();
        turn.Carry();
        turn.Carry();

        Assert.That(turn.End.IsCompleted, Is.True, "It hadn't ended.");
        var ending = await turn.End;
        Assert.That((ending.Failure as PartFailedException)?.Reason, Is.EqualTo(reason));
        Assert.That(ending.Note.Finding, Is.EqualTo(finding));
        Assert.That(Writes(), Is.EqualTo((0, 0)));
    }

    /// <summary>A turn from home to pan 30 and tilt 10, which this token gives up on.</summary>
    private HeadTurn TurnOf(CancellationToken givenUp) =>
        new(new AimAngles(30, 10), givenUp, _run, _pulses, _state, new FaultNotes(new HeadNotes(_journal)), Limits,
            _clock);

    /// <summary>How many pulses each motor was sent.</summary>
    private (int Pan, int Tilt) Writes() => (_pan.Writes.Count, _tilt.Writes.Count);

    /// <summary>Counts one pass's reading, with both motors at this angle.</summary>
    private void Read(double degrees)
    {
        _clock.Advance(Limits.LoopPeriod);
        _run.Count(new SteadyRun.Reading(degrees, degrees));
    }
}
