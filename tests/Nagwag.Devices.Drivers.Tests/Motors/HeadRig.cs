using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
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

    private static readonly HeadLimits Usual = HeadLimits.Provisional;

    /// <summary>How many passes after its first one a quiet head takes to be steady.</summary>
    public static readonly int PassesToSettle = (int)(Usual.SteadyTime / Usual.LoopPeriod);

    /// <summary>How many passes after its first one a start has to settle the head.</summary>
    public static readonly int PassesToTheBound = (int)(Usual.SettleBound / Usual.LoopPeriod);

    /// <summary>How many passes a turn has to land, from the one that takes it.</summary>
    public static readonly int PassesToTheMoveBound = (int)(Usual.MoveBound / Usual.LoopPeriod);

    /// <summary>How many passes after the first one that reads a motor off its pulse it has stalled.</summary>
    public static readonly int PassesToAStall = (int)(Usual.StallTime / Usual.LoopPeriod);

    private readonly HeadLimits _limits;

    /// <summary>Two motors at rest, here or where they usually do, and a driver that hasn't started.</summary>
    public HeadRig(AimAngles? resting = null, HeadLimits? limits = null)
    {
        _limits = limits ?? HeadLimits.Provisional;
        var rest = resting ?? Resting;
        Pan = new PretendServo(Clock, _limits.PanCalibration, rest.PanDegrees);
        Tilt = new PretendServo(Clock, _limits.TiltCalibration, rest.TiltDegrees);
        Driver = DriverOn(Clock);
    }

    /// <summary>The clock both motors and the driver run on.</summary>
    public FakeTimeProvider Clock { get; } = new();

    /// <summary>Where the driver writes how each turn ended.</summary>
    public RecordingHeadJournal Journal { get; } = new();

    /// <summary>The motor that turns the head sideways, with its wire.</summary>
    public PretendServo Pan { get; }

    /// <summary>The motor that tips the head, with its wire.</summary>
    public PretendServo Tilt { get; }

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

    /// <summary>Another driver on the same two motors, on this clock.</summary>
    public HeadDriver DriverOn(TimeProvider clock) => new(Pan, Pan, Tilt, Tilt, _limits, Journal, clock);

    /// <summary>Starts the head, and gives why it failed, or none when it came up.</summary>
    public Task<PartReason?> StartAsync() => FinishAsync(Driver.QualifyAsync(CancellationToken.None));

    /// <summary>Lets passes go by until this start ends, and gives why it failed, or none when it came up.</summary>
    public async Task<PartReason?> FinishAsync(Task start)
    {
        await FirstPassAsync();
        for (int pass = 0; pass < PassesToTheBound && !start.IsCompleted; pass++)
            await PassAsync(1);

        return await ReasonOfAsync(start);
    }

    /// <summary>Waits until the loop has read both angles once, which it does without waiting for the clock.</summary>
    public Task FirstPassAsync() => ReadPastAsync(0);

    /// <summary>Lets this many passes go by, each one read to its end.</summary>
    public async Task PassAsync(int passes)
    {
        for (int pass = 0; pass < passes; pass++)
        {
            int answered = Tilt.AnsweredReads;
            Clock.Advance(_limits.LoopPeriod);
            await ReadPastAsync(answered);
        }
    }

    /// <summary>
    /// Lets one pass go by, and gives the loop a moment to finish it. A pass judges for how long a motor is off its
    /// pulse just after its reads, and a clock that has moved on by then would make that a pass more.
    /// </summary>
    public async Task PassToItsEndAsync()
    {
        await PassAsync(1);
        await Task.Delay(50);
    }

    /// <summary>
    /// Lets a motor that the next pass is the first to read off its pulse stand there, up to the last pass before it
    /// has stalled.
    /// </summary>
    public async Task PassUpToAStallAsync()
    {
        await PassToItsEndAsync();
        await PassAsync(PassesToAStall - 2);
        await PassToItsEndAsync();
    }

    /// <summary>Lets passes go by until each motor was sent this many pulses, which a steady head takes soon.</summary>
    public async Task PassUntilSentAsync((int Pan, int Tilt) writes)
    {
        // A pass sends its pulses a moment after its reads, so each is let go to its end.
        for (int pass = 0; pass <= PassesToTheBound && (Pan.Writes.Count, Tilt.Writes.Count) != writes; pass++)
            await PassToItsEndAsync();

        WaitForWrites(writes);
    }

    /// <summary>
    /// Waits until the head's health gives this reason, or none. A pass's reads end a moment before the pass does.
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
        await PassAsync(1);
        WaitForWrites((2, 2));

        return turn;
    }

    /// <summary>
    /// Holds that both motors still have the pulses of their turn, given a moment in which a wrong stop would come.
    /// </summary>
    public async Task AssertBothHoldAsync(string when)
    {
        await Task.Delay(50);
        Assert.That(Stops, Is.EqualTo((1, 1)), when);
        Assert.That(Pulses, Is.EqualTo((PulseState.Driving, PulseState.Driving)), when);
    }

    /// <summary>
    /// Lets passes go by until this turn ends, and gives why it failed, or none when it landed.
    /// </summary>
    public async Task<PartReason?> FinishTurnAsync(Task turn)
    {
        for (int pass = 0; pass <= PassesToTheMoveBound + PassesToTheBound && !turn.IsCompleted; pass++)
        {
            await PassAsync(1);

            // A turn ends a moment after the pass that ends it.
            await Task.WhenAny(turn, Task.Delay(5));
        }

        return await ReasonOfAsync(turn);
    }

    /// <summary>Every pulse this motor was sent, to the nearest microsecond.</summary>
    public static int[] Microseconds(PretendServo servo) =>
        [.. servo.Writes.Select(pulse => (int)Math.Round(pulse.Microseconds))];

    /// <summary>Holds that this call hasn't ended, given a moment in which a wrong one would.</summary>
    public static async Task StaysOpenAsync(Task call, string when)
    {
        await Task.WhenAny(call, Task.Delay(50));
        Assert.That(call.IsCompleted, Is.False, when);
    }

    /// <summary>Why the head failed this call, or none when it ended well.</summary>
    public static async Task<PartReason?> ReasonOfAsync(Task call)
    {
        try
        {
            await call.WaitAsync(Patience);
            return null;
        }
        catch (PartFailedException failed) when (failed.Part is DevicePart.HeadPosition)
        {
            return failed.Reason;
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => Driver.DisposeAsync();

    /// <summary>
    /// Waits until the tilt has answered more reads than this. It is read last, so its answer says both were read.
    /// </summary>
    private async Task ReadPastAsync(int answered)
    {
        long since = TimeProvider.System.GetTimestamp();
        while (Tilt.AnsweredReads <= answered && TimeProvider.System.GetElapsedTime(since) < Patience)
            await Task.Delay(1);
        Assert.That(Tilt.AnsweredReads, Is.GreaterThan(answered), "The loop made no pass.");
    }
}
