using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Supply;
using Nagwag.Devices.Drivers.Tests.Motors.Notes;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors;

/// <summary>
/// The head's driver over two pretend motors at rest away from home, on a clock that only the test moves.
/// </summary>
internal sealed class HeadRig : IAsyncDisposable
{
    /// <summary>The most real time a test waits for the loop, far past what it needs.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>Where both motors rest unless a test says otherwise, in whole degrees.</summary>
    public static readonly AimAngles Resting = new(7, -4);

    /// <summary>How long a wait looks again at once, before it rests between two looks.</summary>
    private static readonly TimeSpan LooksAtOnce = TimeSpan.FromMilliseconds(20);

    private static readonly HeadLimits Usual = HeadLimits.Provisional;

    /// <summary>How many passes after the first one whose reading counts a quiet head takes to be steady.</summary>
    public static readonly int PassesToSettle = (int)(Usual.SteadyTime / Usual.LoopPeriod);

    /// <summary>How many passes after the first one whose reading counts the head has to be steady.</summary>
    public static readonly int PassesToTheBound = (int)(Usual.SettleBound / Usual.LoopPeriod);

    /// <summary>How many passes a turn has to land, from the one that takes it.</summary>
    public static readonly int PassesToTheMoveBound = (int)(Usual.MoveBound / Usual.LoopPeriod);

    /// <summary>How many passes after the first one that reads a motor off its pulse it has stalled.</summary>
    public static readonly int PassesToAStall = (int)(Usual.StallTime / Usual.LoopPeriod);

    /// <summary>How many passes apart two rounds of the motors' temperatures begin.</summary>
    public static readonly int PassesToARound = (int)(Usual.SampleReadPeriod / Usual.LoopPeriod);

    /// <summary>How many passes a round of the motors' temperatures counts for.</summary>
    public static readonly int PassesToTheStaleAge = (int)(Usual.SampleStaleAge / Usual.LoopPeriod);

    /// <summary>How long after its last edge the pretend switch opens, as a real one may.</summary>
    public static readonly TimeSpan SwitchOpensAfter = TimeSpan.FromSeconds(0.6);

    /// <summary>
    /// How many passes after a start's first one a reading counts: the switch opens after the first pass's edge, one
    /// more pass sees that too, the power is back in the pass after that, and the wires get their time to settle.
    /// </summary>
    public static readonly int PassesUntilReadingsCount =
        (int)(SwitchOpensAfter / Usual.LoopPeriod) + 2 + (int)(Usual.SupplySettleTime / Usual.LoopPeriod);

    /// <summary>
    /// How many passes after the first one that sees the power back a quiet head is known: the wires settle, and then
    /// the head stands steady.
    /// </summary>
    public static readonly int PassesFromPowerToSteady =
        (int)((Usual.SupplySettleTime + Usual.SteadyTime) / Usual.LoopPeriod);

    /// <summary>
    /// How many passes of a start make no edge, while the switch is watched to open. Its first pass made one, and the
    /// second pass in a row that finds the power gone makes the next.
    /// </summary>
    private static readonly int PassesWithoutAnEdge = (int)(SwitchOpensAfter / Usual.LoopPeriod);

    private readonly HeadLimits _limits;
    private readonly FakeTimeProvider _clock;
    private readonly Lock _moves = new();
    private HeadDriver _latest;
    private long? _latestSince;

    /// <summary>
    /// Two motors at rest, here or where they usually do, behind a switch that closes at once and wires that wake at
    /// once unless told otherwise, and a driver that hasn't started, all on this clock or on a plain one.
    /// </summary>
    public HeadRig(AimAngles? resting = null, HeadLimits? limits = null, FakeTimeProvider? clock = null,
        TimeSpan switchClosesAfter = default, TimeSpan? switchOpensAfter = null, TimeSpan wiresWakeAfter = default)
    {
        _clock = clock ?? new FakeTimeProvider();
        _limits = limits ?? HeadLimits.Provisional;
        var rest = resting ?? Resting;
        Switch = new PretendSupplySwitch(Clock, switchOpensAfter ?? SwitchOpensAfter, switchClosesAfter);
        Pan = new PretendServo(Clock, _limits.PanCalibration, rest.PanDegrees);
        Tilt = new PretendServo(Clock, _limits.TiltCalibration, rest.TiltDegrees);
        foreach (var motor in new[] { Pan, Tilt }) motor.TakePowerFrom(Switch, wiresWakeAfter);
        Driver = DriverOn(Clock);
    }

    /// <summary>The clock both motors and the driver run on, to read the time from. Only the rig moves it.</summary>
    public TimeProvider Clock => _clock;

    /// <summary>Where the driver writes how its start and each turn ended.</summary>
    public RecordingHeadJournal Journal { get; } = new();

    /// <summary>The motor that turns the head sideways, with its wire.</summary>
    public PretendServo Pan { get; }

    /// <summary>The motor that tips the head, with its wire.</summary>
    public PretendServo Tilt { get; }

    /// <summary>The probe on the pan's motor, which is cool until a test says otherwise.</summary>
    public PretendTemperatureProbe PanProbe { get; } = new();

    /// <summary>The probe on the tilt's motor, just as cool.</summary>
    public PretendTemperatureProbe TiltProbe { get; } = new();

    /// <summary>The switch in both motors' supply, which the driver's edges keep closed.</summary>
    public PretendSupplySwitch Switch { get; }

    /// <summary>The driver under test.</summary>
    public HeadDriver Driver { get; }

    /// <summary>What both motors' pulses do, as the driver holds it.</summary>
    public (PulseState Pan, PulseState Tilt) Pulses =>
        (Driver.State.PulseOf(AimAxis.Pan), Driver.State.PulseOf(AimAxis.Tilt));

    /// <summary>How often each motor was told to stop.</summary>
    public (int Pan, int Tilt) Stops => (Pan.Stops, Tilt.Stops);

    /// <summary>Every pulse that either motor was sent.</summary>
    public IEnumerable<PulseWidth> Writes => Pan.Writes.Concat(Tilt.Writes);

    /// <summary>The motor of this axis.</summary>
    public PretendServo MotorOf(AimAxis axis) => axis is AimAxis.Pan ? Pan : Tilt;

    /// <summary>The probe on this axis's motor.</summary>
    public PretendTemperatureProbe ProbeOf(AimAxis axis) => axis is AimAxis.Pan ? PanProbe : TiltProbe;

    /// <summary>
    /// Another driver on the same two motors, on this clock, with its edges on this line or straight on the switch.
    /// From here on the passes and the rounds counted are its own.
    /// </summary>
    [MemberNotNull(nameof(_latest))]
    public HeadDriver DriverOn(TimeProvider clock, IHeartbeatLine? heartbeat = null)
    {
        _latestSince = null;
        var pan = new MotorPorts(Pan, Pan, PanProbe);
        var tilt = new MotorPorts(Tilt, Tilt, TiltProbe);
        return _latest = new HeadDriver(pan: pan, tilt: tilt, heartbeat ?? Switch, Switch, _limits, Journal, clock);
    }

    /// <summary>Starts the head, and gives why it failed, or none when it came up.</summary>
    public Task<PartReason?> StartAsync() => FinishAsync(Driver.QualifyAsync(CancellationToken.None));

    /// <summary>
    /// Lets passes go by until this start ends, and gives why it failed, or none when it came up. It gets as many as a
    /// head that never stands steady takes, or this many.
    /// </summary>
    public async Task<PartReason?> FinishAsync(Task start, int? within = null)
    {
        await FirstPassAsync().ConfigureAwait(false);
        int passes = within ?? PassesUntilReadingsCount + PassesToTheBound;

        // Its caller hears a moment after the pass that decides the start, and no pass may go by in between.
        for (int pass = 0; pass < passes && !IsOver(); pass++) await PassAsync(1).ConfigureAwait(false);

        return await ReasonOfAsync(start).ConfigureAwait(false);

        bool IsOver() => start.IsCompleted || _latest.IsStartDecided;
    }

    /// <summary>Lets passes go by, from a start's first one, up to the first one whose reading counts.</summary>
    public async Task PassUntilReadingsCountAsync()
    {
        await FirstPassAsync().ConfigureAwait(false);
        await PassAsync(PassesUntilReadingsCount).ConfigureAwait(false);
    }

    /// <summary>
    /// Waits until the loop's first pass and the first round of temperatures have ended. Neither waits for the clock.
    /// </summary>
    public async Task FirstPassAsync()
    {
        _latestSince ??= Clock.GetTimestamp();
        await PassHasEndedAsync(0).ConfigureAwait(false);
        await RoundHasEndedAsync(0).ConfigureAwait(false);
    }

    /// <summary>
    /// Moves the clock on by this much and waits for nothing, for a test that holds the loop in a call or lets it stand
    /// still. A move that is under way ends first.
    /// </summary>
    public void MoveTheClock(TimeSpan by)
    {
        // The fake clock drops a tick when its time changes while it is still giving that one, as a move from the
        // loop's own thread in the middle of a pass could make it do.
        lock (_moves) _clock.Advance(by);
    }

    /// <summary>
    /// Lets this many passes go by, each one to its end, and the round of temperatures too that one brings. Whatever a
    /// pass tells a motor, or judges by the clock, is done before the clock moves on.
    /// </summary>
    public async Task PassAsync(int passes)
    {
        for (int pass = 0; pass < passes; pass++)
        {
            // The test may have moved the clock itself, or let go of a read, so what that began ends first.
            await ComesToRestAsync().ConfigureAwait(false);
            int ended = _latest.PassesEnded;
            int rounds = _latest.TemperatureRoundsEnded;
            int due = RoundsDue();

            MoveTheClock(_limits.LoopPeriod);
            await PassHasEndedAsync(ended).ConfigureAwait(false);
            if (RoundsDue() > due) await RoundHasEndedAsync(rounds).ConfigureAwait(false);
        }

        await ComesToRestAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Moves the clock on in small steps until one more pass has ended than this many, or than have by now. A pass with
    /// a read that hangs takes longer than its period.
    /// </summary>
    public async Task PassWithAReadHungAsync(int? ended = null)
    {
        int before = ended ?? _latest.PassesEnded;
        long since = TimeProvider.System.GetTimestamp();
        while (_latest.PassesEnded == before && TimeProvider.System.GetElapsedTime(since) < Patience)
        {
            MoveTheClock(TimeSpan.FromMilliseconds(10));
            await Task.Delay(1).ConfigureAwait(false);
        }

        Assert.That(_latest.PassesEnded, Is.GreaterThan(before), "The loop ended no pass.");
    }

    /// <summary>
    /// Lets passes go by until the next round of temperatures has ended, and one more, which goes by what it said.
    /// </summary>
    public async Task NextRoundAsync()
    {
        int due = RoundsDue();
        while (RoundsDue() == due) await PassAsync(1).ConfigureAwait(false);
        await PassAsync(1).ConfigureAwait(false);
    }

    /// <summary>
    /// Lets go of a probe's read while it is still in time, waits until its round has ended, and lets one more pass go
    /// by, which goes by what the round said.
    /// </summary>
    public async Task AnswerAsync(HungCall hung)
    {
        int rounds = _latest.TemperatureRoundsEnded;
        hung.LetGo();
        await RoundHasEndedAsync(rounds).ConfigureAwait(false);
        await PassAsync(1).ConfigureAwait(false);
    }

    /// <summary>Lets passes go by until each motor was sent this many pulses, which a steady head takes soon.</summary>
    public async Task PassUntilSentAsync((int Pan, int Tilt) writes)
    {
        for (int pass = 0; pass <= PassesToTheBound && (Pan.Writes.Count, Tilt.Writes.Count) != writes; pass++)
            await PassAsync(1).ConfigureAwait(false);

        Assert.That((Pan.Writes.Count, Tilt.Writes.Count), Is.EqualTo(writes));
    }

    /// <summary>
    /// Waits until the head's health gives this reason, or none, for a test that moves the clock itself.
    /// </summary>
    public void WaitForReason(PartReason? reason) =>
        Assert.That(() => Driver.State.CheckPosition().Reason, Is.EqualTo(reason).After(Patience.Seconds).Seconds
            .PollEvery(1).MilliSeconds);

    /// <summary>Waits until each motor was told to stop this often.</summary>
    public void WaitForStops((int Pan, int Tilt) stops) =>
        Assert.That(() => Stops, Is.EqualTo(stops).After(Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);

    /// <summary>Waits until each motor was sent this many pulses, failed ones too.</summary>
    public void WaitForWrites((int Pan, int Tilt) writes) =>
        Assert.That(() => (Pan.Writes.Count, Tilt.Writes.Count),
            Is.EqualTo(writes).After(Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);

    /// <summary>Asks for this aim, and gives the call, still under way unless the head refused it.</summary>
    public Task AimAsync(int panDegrees, int tiltDegrees, CancellationToken cancellationToken = default) =>
        Driver.AimAtAsync(new AimAngles(panDegrees, tiltDegrees), cancellationToken);

    /// <summary>Why the head refuses this aim, with no pass going by.</summary>
    public Task<PartReason?> ReasonOfAimAsync(int panDegrees, int tiltDegrees) =>
        ReasonOfAsync(AimAsync(panDegrees, tiltDegrees));

    /// <summary>Turns the head to this aim, and gives why that failed, or none when it landed.</summary>
    public Task<PartReason?> TurnAsync(int panDegrees, int tiltDegrees) =>
        FinishTurnAsync(AimAsync(panDegrees, tiltDegrees));

    /// <summary>
    /// Asks a head that was never turned for pan 30 and tilt 10, and gives the call once both motors were sent there.
    /// </summary>
    public async Task<Task> BeginATurnAsync(CancellationToken cancellationToken = default)
    {
        var turn = AimAsync(30, 10, cancellationToken);
        await PassAsync(1).ConfigureAwait(false);
        WaitForWrites((2, 2));

        return turn;
    }

    /// <summary>
    /// How many edges a head that has come up owes by now: one for each pass that has ended, but for those of its start
    /// that watched the switch open.
    /// </summary>
    public int EdgesOwed => Driver.PassesEnded - PassesWithoutAnEdge;

    /// <summary>Holds that both motors still have the pulses of their turn.</summary>
    public void AssertBothHold(string when)
    {
        Assert.That(Stops, Is.EqualTo((1, 1)), when);
        Assert.That(Pulses, Is.EqualTo((PulseState.Driving, PulseState.Driving)), when);
    }

    /// <summary>
    /// Holds that health answers the head and the motors' supply, both ok, or both held down by this reason, with this
    /// one beside it for the head alone.
    /// </summary>
    public async Task AssertHeadAndSupplyAsync(PartReason? reason, string when, PartReason? beside = null)
    {
        PartHealth[] both = [HealthOf(DevicePart.HeadPosition, beside), HealthOf(DevicePart.ServoSupply)];
        var health = await Driver.CheckHealthAsync(CancellationToken.None).ConfigureAwait(false);
        Assert.That(health, Is.EqualTo(both), when);
        return;

        PartHealth HealthOf(DevicePart part, PartReason? second = null) =>
            reason is { } held ? new PartHealth(part, PartCondition.Unavailable, held, second) : PartHealth.Ok(part);
    }

    /// <summary>
    /// Lets passes go by until this turn ends, and gives why it failed, or none when it landed. For one that waits
    /// behind another, let that other one end first.
    /// </summary>
    public async Task<PartReason?> FinishTurnAsync(Task turn)
    {
        // The end of this call's own turn, kept by the very look that finds it, since the next may find it gone. An
        // aim that waited behind another gets its turn with no pass going by. A test that moved the clock itself may
        // have a pass under way here, and a look that finds nothing in it is only made again.
        Task? itsEnd = null;
        await WaitUntilAsync(() => turn.IsCompleted || (itsEnd ??= _latest.TurnInHand) is not null)
            .ConfigureAwait(false);
        Assert.That(turn.IsCompleted || itsEnd is not null, Is.True, "No turn was asked of the loop.");

        for (int pass = 0; pass <= PassesToTheMoveBound + PassesToTheBound && !IsOver(); pass++)
        {
            await PassAsync(1).ConfigureAwait(false);

            // Once the loop has ended this very turn, only its caller is waited for, and no pass may go by. The turn
            // behind it may be in hand by then, before that caller has heard.
            await WaitUntilAsync(IsHeardOrUnderWay).ConfigureAwait(false);
            Assert.That(IsHeardOrUnderWay(), Is.True, "A turn ended, and its caller never heard.");
        }

        return await ReasonOfAsync(turn).ConfigureAwait(false);

        // One that a test's own pass has ended needs no other pass either.
        bool IsOver() => turn.IsCompleted || itsEnd is { IsCompleted: true };

        bool IsHeardOrUnderWay() => turn.IsCompleted || itsEnd is { IsCompleted: false };
    }

    /// <summary>Waits until the loop has a turn to carry, for an aim that waited behind another.</summary>
    public async Task WaitForATurnAsync()
    {
        Task? itsEnd = null;
        await WaitUntilAsync(() => (itsEnd ??= _latest.TurnInHand) is not null).ConfigureAwait(false);
        Assert.That(itsEnd, Is.Not.Null, "No turn was asked of the loop.");
    }

    /// <summary>Every pulse this motor was sent, to the nearest microsecond.</summary>
    public static int[] Microseconds(PretendServo servo) =>
        [.. servo.Writes.Select(pulse => (int)Math.Round(pulse.Microseconds))];

    /// <summary>Holds that this call hasn't ended, given a moment in which a wrong one would.</summary>
    public static async Task StaysOpenAsync(Task call, string when)
    {
        await Task.WhenAny(call, Task.Delay(50)).ConfigureAwait(false);
        Assert.That(call.IsCompleted, Is.False, when);
    }

    /// <summary>Why the head failed this call, or none when it ended well.</summary>
    public static async Task<PartReason?> ReasonOfAsync(Task call)
    {
        await Task.WhenAny(call, Task.Delay(Patience)).ConfigureAwait(false);
        Assert.That(call.IsCompleted, Is.True, "The call never ended.");

        try
        {
            await call.ConfigureAwait(false);
            return null;
        }
        catch (PartFailedException failed) when (failed.Part is DevicePart.HeadPosition)
        {
            return failed.Reason;
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => Driver.DisposeAsync();

    /// <summary>Waits until the loop has ended more passes than this.</summary>
    private async Task PassHasEndedAsync(int ended)
    {
        await WaitUntilAsync(() => _latest.PassesEnded > ended).ConfigureAwait(false);
        Assert.That(_latest.PassesEnded, Is.GreaterThan(ended), "The loop ended no pass.");
    }

    /// <summary>
    /// Waits until the loop and the temperature reader both wait for the clock, or a probe's read hangs, which no wait
    /// would end.
    /// </summary>
    private async Task ComesToRestAsync()
    {
        await WaitUntilAsync(IsAtRest).ConfigureAwait(false);
        Assert.That(IsAtRest(), Is.True, "The loop or the reader never came to rest.");
        return;

        bool IsAtRest() => _latest.IsLoopAtRest && (_latest.IsReaderAtRest || IsAProbeHanging);
    }

    /// <summary>Whether a read hangs in one of the probes now.</summary>
    private bool IsAProbeHanging => PanProbe.IsHanging || TiltProbe.IsHanging;

    /// <summary>Waits until the reader has ended more rounds than this, or a probe hangs, for then none ends.</summary>
    private async Task RoundHasEndedAsync(int ended)
    {
        await WaitUntilAsync(IsOver).ConfigureAwait(false);
        Assert.That(IsOver(), Is.True, "The reader ended no round of temperatures.");
        return;

        bool IsOver() => _latest.TemperatureRoundsEnded > ended || IsAProbeHanging;
    }

    /// <summary>How many rounds of temperatures have come due since the driver's start, by the clock alone.</summary>
    private int RoundsDue() =>
        (int)(Clock.GetElapsedTime(_latestSince ??= Clock.GetTimestamp()) / _limits.SampleReadPeriod);

    /// <summary>Waits in real time until this is so, or the patience is over.</summary>
    private static async Task WaitUntilAsync(Func<bool> isSo)
    {
        long since = TimeProvider.System.GetTimestamp();
        while (!isSo() && TimeProvider.System.GetElapsedTime(since) is var waited && waited < Patience)
        {
            // Task.Yield would go back to the caller's own thread, which a test may be blocking.
            // Most waits last microseconds, and the shortest delay on Windows about 15 ms.
            if (waited < LooksAtOnce) await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
            else await Task.Delay(1).ConfigureAwait(false);
        }
    }
}
