using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Loop;
using Nagwag.Devices.Drivers.Motors.Protection;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors.Loop;

/// <summary>
/// A turn looks once in each pass whether its caller gave up. A stuck motor is judged by that look, so a caller who
/// gives up just after it must never get a hold that nobody judged.
/// </summary>
public sealed class HeadTurnLookTests
{
    private static readonly HeadLimits Limits = HeadLimits.Provisional;

    /// <summary>
    /// A caller who gives up in the middle of a pass changes nothing in that pass. The next one says it is about to
    /// hold the head, and does.
    /// </summary>
    [Test]
    public void ACallerWhoGivesUpInTheMiddleOfAPass_IsHeardInTheNext()
    {
        // A steady head, with no loop: the test makes each pass itself.
        var clock = new FakeTimeProvider();
        var pan = new PretendServo(clock, Limits.PanCalibration, 0);
        var tilt = new PretendServo(clock, Limits.TiltCalibration, 0);
        var run = new SteadyRun(Limits, clock);
        var state = new HeadState(Limits, clock);
        var pulses = new HeadPulses(pan, tilt, run, new StallWatch(Limits, clock), state, Limits);
        pulses.StopBoth();
        for (int pass = 0; pass <= HeadRig.PassesToSettle; pass++) Read(run, clock, 0);
        state.Settle(AimAngles.Home);

        using var givingUp = new CancellationTokenSource();
        var turn = new HeadTurn(new AimAngles(30, 10), givingUp.Token, run, pulses, state, Limits, clock);
        turn.Look();
        turn.Carry();
        Assert.That((pan.Writes.Count, tilt.Writes.Count), Is.EqualTo((2, 2)), "as it begins");

        Read(run, clock, 5);
        turn.Look();
        givingUp.Cancel();
        Assert.That(turn.IsAboutToHold, Is.False, "in the pass it gave up in");
        turn.Carry();
        Assert.That((pan.Writes.Count, tilt.Writes.Count), Is.EqualTo((2, 2)), "in the pass it gave up in");

        Read(run, clock, 8);
        turn.Look();
        Assert.That(turn.IsAboutToHold, Is.True, "in the next");
        turn.Carry();
        Assert.That((pan.Writes.Count, tilt.Writes.Count), Is.EqualTo((3, 3)), "in the next");
    }

    /// <summary>Counts one pass's reading, with both motors at this angle.</summary>
    private static void Read(SteadyRun run, FakeTimeProvider clock, double degrees)
    {
        clock.Advance(Limits.LoopPeriod);
        run.Count(new SteadyRun.Reading(degrees, degrees));
    }
}
