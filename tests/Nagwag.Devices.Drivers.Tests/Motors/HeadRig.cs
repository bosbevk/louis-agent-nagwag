using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Motors;

/// <summary>
/// The head's driver over two pretend motors at rest away from home, on a clock that only the test moves.
/// </summary>
internal sealed class HeadRig : IAsyncDisposable
{
    /// <summary>The most real time a test waits for the loop, far past what it needs.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>Where both motors rest, in whole degrees.</summary>
    public static readonly AimAngles Resting = new(7, -4);

    private static readonly HeadLimits Limits = HeadLimits.Provisional;

    /// <summary>How many passes after its first one a quiet head takes to be steady.</summary>
    public static readonly int PassesToSettle = (int)(Limits.SteadyTime / Limits.LoopPeriod);

    /// <summary>How many passes after its first one a start has to settle the head.</summary>
    public static readonly int PassesToTheBound = (int)(Limits.SettleBound / Limits.LoopPeriod);

    /// <summary>Two motors at rest, and a driver that hasn't started.</summary>
    public HeadRig()
    {
        Pan = new PretendServo(Clock, Limits.PanCalibration, Resting.PanDegrees);
        Tilt = new PretendServo(Clock, Limits.TiltCalibration, Resting.TiltDegrees);
        Driver = DriverOn(Clock);
    }

    /// <summary>The clock both motors and the driver run on.</summary>
    public FakeTimeProvider Clock { get; } = new();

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
    public HeadDriver DriverOn(TimeProvider clock) => new(Pan, Pan, Tilt, Tilt, Limits, clock);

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
            Clock.Advance(Limits.LoopPeriod);
            await ReadPastAsync(answered);
        }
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

    /// <summary>Why the head refuses this aim, or none when it lands.</summary>
    public Task<PartReason?> ReasonOfAimAsync(int panDegrees, int tiltDegrees) =>
        ReasonOfAsync(Driver.AimAtAsync(new AimAngles(panDegrees, tiltDegrees), CancellationToken.None));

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
