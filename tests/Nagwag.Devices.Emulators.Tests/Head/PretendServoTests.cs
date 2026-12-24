using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Emulators.Tests.Head;

/// <summary>
/// The pretend motor turns as its pulse asks, in the time a motor takes, and goes wrong only in the way a test asked.
/// </summary>
public sealed class PretendServoTests
{
    /// <summary>How far the motor turns in one pass of 50 ms, at 60 degrees in 0.13 s.</summary>
    private const double DegreesInOnePass = 23.077;

    private static readonly MotorCalibration Bare = MotorCalibration.Provisional;
    private static readonly TimeSpan OnePass = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>An axis turned through gears, whose volts and pulse fall as its angle rises.</summary>
    private static readonly MotorCalibration Geared = new(
        new MotorCalibration.Point(-36, 2.97, new PulseWidth(2300)),
        new MotorCalibration.Point(36, 0.33, new PulseWidth(700)),
        firstEndVolts: 3.30, secondEndVolts: 0, homeDegrees: 0);

    private FakeTimeProvider _clock = null!;

    /// <summary>A clock that only the test moves.</summary>
    [SetUp]
    public void SetUp() => _clock = new FakeTimeProvider();

    /// <summary>
    /// A motor rests at the angle it was put at, and its wire gives the volts that its own axis's calibration says.
    /// </summary>
    [Test]
    public async Task AMotorAtRest_ReadsTheVoltsOfItsOwnCalibration()
    {
        Assert.That(await VoltsAsync(Resting(7)), Is.EqualTo(1.778).Within(0.001));
        Assert.That(await VoltsAsync(Resting(-4)), Is.EqualTo(1.577).Within(0.001));
        Assert.That(await VoltsAsync(new PretendServo(_clock, Geared, 7)), Is.EqualTo(1.393).Within(0.001));
    }

    /// <summary>A pulse turns the motor as the clock moves, never at once, and it stops at the pulse's angle.</summary>
    [Test]
    public void APulse_TurnsTheMotorAsTheClockMoves()
    {
        var servo = Resting(0);

        servo.SendPulse(Bare.PulseAt(35));
        Assert.That(servo.Degrees, Is.Zero);

        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.EqualTo(DegreesInOnePass).Within(0.001));

        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.EqualTo(35).Within(0.001));
    }

    /// <summary>On an axis whose pulse falls as its angle rises, the motor still turns to the angle meant.</summary>
    [Test]
    public async Task AGearedMotor_TurnsToItsPulsesAngle()
    {
        var servo = new PretendServo(_clock, Geared, restDegrees: 7);

        servo.SendPulse(new PulseWidth(722));
        _clock.Advance(OnePass * 4);

        Assert.That(servo.Degrees, Is.EqualTo(35).Within(0.05));
        Assert.That(await VoltsAsync(servo), Is.EqualTo(0.367).Within(0.002));
    }

    /// <summary>A motor whose pulse stops halfway stays there, and goes on from there with its next pulse.</summary>
    [Test]
    public void WithNoPulse_TheMotorStaysWhereItStands()
    {
        var servo = Resting(0);
        servo.SendPulse(Bare.PulseAt(35));
        _clock.Advance(OnePass);

        servo.StopPulse();
        _clock.Advance(OnePass * 10);
        Assert.That(servo.Pulse, Is.Null);
        Assert.That(servo.Degrees, Is.EqualTo(DegreesInOnePass).Within(0.001));

        servo.SendPulse(Bare.PulseAt(35));
        Assert.That(servo.Degrees, Is.EqualTo(DegreesInOnePass).Within(0.001));
        _clock.Advance(OnePass);
        Assert.That(servo.Pulse, Is.EqualTo(Bare.PulseAt(35)));
        Assert.That(servo.Degrees, Is.EqualTo(35).Within(0.001));
    }

    /// <summary>A frozen motor ignores its pulse, and turns on from where it stood once it is mended.</summary>
    [Test]
    public void AFrozenMotor_StaysPut_UntilItIsMended()
    {
        var servo = Resting(0);
        servo.SendPulse(Bare.PulseAt(35));
        _clock.Advance(OnePass);

        servo.Freeze();
        _clock.Advance(OnePass * 10);
        Assert.That(servo.Degrees, Is.EqualTo(DegreesInOnePass).Within(0.001));

        servo.Mend();
        Assert.That(servo.Degrees, Is.EqualTo(DegreesInOnePass).Within(0.001));
        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.EqualTo(35).Within(0.001));
    }

    /// <summary>
    /// A wire that wanders swings between two readings while the motor stands still, until it is mended.
    /// </summary>
    [Test]
    public async Task AWanderingWire_SwingsBetweenTwoReadings_UntilItIsMended()
    {
        var servo = Resting(7);

        servo.Wander(2);
        double[] wandering =
            [await DegreesReadAsync(servo), await DegreesReadAsync(servo), await DegreesReadAsync(servo)];
        Assert.That(wandering, Is.EqualTo(new[] { 7.0, 9.0, 7.0 }).Within(0.001));
        Assert.That(servo.Degrees, Is.EqualTo(7));

        servo.Mend();
        double[] quiet = [await DegreesReadAsync(servo), await DegreesReadAsync(servo)];
        Assert.That(quiet, Is.EqualTo(new[] { 7.0, 7.0 }).Within(0.001));
    }

    /// <summary>
    /// A wire stuck at one voltage gives it at every read, here past anything its motor can say, while the motor stands
    /// where it did, until it is mended.
    /// </summary>
    [Test]
    public async Task AWireStuckAtOneVoltage_ReadsIt_WhateverTheMotorDoes_UntilItIsMended()
    {
        var servo = Resting(7);

        servo.StickWireAt(3.41);
        double[] stuck = [await VoltsAsync(servo), await VoltsAsync(servo)];
        Assert.That(stuck, Is.EqualTo(new[] { 3.41, 3.41 }));
        Assert.That(await DegreesReadAsync(servo), Is.NaN);
        Assert.That(servo.Degrees, Is.EqualTo(7));

        servo.Mend();
        Assert.That(await VoltsAsync(servo), Is.EqualTo(1.778).Within(0.001));
    }

    /// <summary>A motor that fits badly comes to rest beside its pulse's angle, and on it once it is mended.</summary>
    [Test]
    public void AMotorThatLandsOff_RestsBesideItsPulsesAngle()
    {
        var servo = Resting(0);
        servo.LandOffBy(-0.8);

        servo.SendPulse(Bare.PulseAt(35));
        _clock.Advance(OnePass * 4);
        Assert.That(servo.Degrees, Is.EqualTo(34.2).Within(0.001));

        servo.Mend();
        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.EqualTo(35).Within(0.001));
    }

    /// <summary>
    /// A motor that drifts comes to rest a little further off at each new pulse, and not when it gets the same one
    /// again or is let go. Once mended it lands on its pulse's angle.
    /// </summary>
    [Test]
    public void AMotorThatDrifts_LandsFurtherOff_AtEachNewPulse()
    {
        var servo = Resting(0);
        servo.LandOffBy(-4);
        servo.SendPulse(Bare.PulseAt(20));
        servo.DriftBy(-0.6);
        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.EqualTo(16).Within(0.001), "before a new pulse");

        servo.SendPulse(Bare.PulseAt(24));
        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.EqualTo(19.4).Within(0.001), "the first");

        servo.SendPulse(Bare.PulseAt(24));
        servo.StopPulse();
        servo.SendPulse(Bare.PulseAt(25));
        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.EqualTo(19.8).Within(0.001), "the second");

        servo.Mend();
        servo.SendPulse(Bare.PulseAt(26));
        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.EqualTo(26).Within(0.001), "mended");
    }

    /// <summary>
    /// A jammed motor turns as far as its jam and no further, however its pulse is changed. Freed with its pulse on, it
    /// turns on to that pulse's angle.
    /// </summary>
    [Test]
    public void AJammedMotor_StopsAtTheJam_AndTurnsOnOnceFreed()
    {
        var servo = Resting(0);
        servo.JamAt(28);

        servo.SendPulse(Bare.PulseAt(30));
        _clock.Advance(OnePass * 4);
        Assert.That(servo.Degrees, Is.EqualTo(28).Within(0.001));

        servo.SendPulse(Bare.PulseAt(35));
        _clock.Advance(OnePass * 4);
        Assert.That(servo.Degrees, Is.EqualTo(28).Within(0.001), "with a pulse that asks for more");

        servo.Mend();
        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.EqualTo(35).Within(0.001), "once freed");
    }

    /// <summary>A motor freed from its jam with its pulse off stays where the jam held it.</summary>
    [Test]
    public void AJammedMotor_FreedWithNoPulse_StaysWhereItStands()
    {
        var servo = Resting(0);
        servo.JamAt(28);
        servo.SendPulse(Bare.PulseAt(30));
        _clock.Advance(OnePass * 4);

        servo.StopPulse();
        servo.Mend();
        _clock.Advance(OnePass * 10);

        Assert.That(servo.Degrees, Is.EqualTo(28).Within(0.001));
    }

    /// <summary>
    /// A motor turned by hand stands at that angle at once and is kept there, with no pulse, with the one it has and
    /// with a new one, until it is mended. Then it turns back to its pulse.
    /// </summary>
    [Test]
    public async Task AMotorTurnedByHand_IsKeptThere_PulseOrNoPulse()
    {
        var servo = Resting(0);
        servo.TurnByHandTo(10);
        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.EqualTo(10), "with no pulse");
        Assert.That(await DegreesReadAsync(servo), Is.EqualTo(10).Within(0.001));

        servo.SendPulse(Bare.PulseAt(35));
        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.EqualTo(10), "with a new pulse");

        servo.TurnByHandTo(-6.1);
        _clock.Advance(OnePass * 10);
        Assert.That(servo.Degrees, Is.EqualTo(-6.1), "with its pulse on");

        servo.Mend();
        _clock.Advance(OnePass * 4);
        Assert.That(servo.Degrees, Is.EqualTo(35).Within(0.001), "once mended");
    }

    /// <summary>
    /// A motor that sags when limp turns as the clock moves for as long as it has no pulse, and follows its pulse as
    /// usual while it has one. Once mended it stays where it is.
    /// </summary>
    [Test]
    public void AMotorThatSagsWhenLimp_TurnsOnlyWithNoPulse()
    {
        var servo = Resting(0);
        servo.SagWhenLimpBy(-10);

        servo.SendPulse(Bare.PulseAt(20));
        _clock.Advance(OnePass * 10);
        Assert.That(servo.Degrees, Is.EqualTo(20).Within(0.001), "with its pulse on");

        servo.StopPulse();
        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.EqualTo(19.5).Within(0.001), "a pass without one");
        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.EqualTo(19).Within(0.001), "two passes without one");

        servo.Mend();
        _clock.Advance(OnePass * 10);
        Assert.That(servo.Degrees, Is.EqualTo(19).Within(0.001), "once mended");
    }

    /// <summary>
    /// A slow starter stands still for its delay after each new pulse, the second as much as the first, and turns at
    /// its usual speed after that.
    /// </summary>
    [Test]
    public void AMotorThatStartsLate_WaitsAfterEachNewPulse()
    {
        var servo = Resting(0);
        servo.StartLateBy(OnePass * 2);

        servo.SendPulse(Bare.PulseAt(35));
        _clock.Advance(OnePass * 2);
        Assert.That(servo.Degrees, Is.Zero);
        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.EqualTo(DegreesInOnePass).Within(0.001));

        servo.SendPulse(Bare.PulseAt(0));
        _clock.Advance(OnePass * 2);
        Assert.That(servo.Degrees, Is.EqualTo(DegreesInOnePass).Within(0.001), "after the second pulse");
        _clock.Advance(OnePass);
        Assert.That(servo.Degrees, Is.Zero.Within(0.001));
    }

    /// <summary>
    /// One wrong reading says the angle the test chose, while the motor stands still, and the next is true.
    /// </summary>
    [Test]
    public async Task AMisreadWire_IsWrongOnce_ThenTrueAgain()
    {
        var servo = Resting(35);

        servo.MisreadOnceAs(41);

        double[] read = [await DegreesReadAsync(servo), await DegreesReadAsync(servo)];
        Assert.That(read, Is.EqualTo(new[] { 41.0, 35.0 }).Within(0.001));
        Assert.That(servo.Degrees, Is.EqualTo(35));
    }

    /// <summary>A wire that can't be read throws, and never gives a number, until it is mended.</summary>
    [Test]
    public async Task AnUnreadableWire_Throws_UntilItIsMended()
    {
        var servo = Resting(7);

        servo.FailReads();
        Assert.That(() => VoltsAsync(servo), Throws.TypeOf<IOException>());
        Assert.That(() => VoltsAsync(servo), Throws.TypeOf<IOException>());

        servo.Mend();
        Assert.That(await VoltsAsync(servo), Is.EqualTo(1.778).Within(0.001));
    }

    /// <summary>
    /// A read that hangs answers only once the test lets it go, with where the motor stands then, and the next read is
    /// a good one.
    /// </summary>
    [Test]
    public async Task AHungRead_AnswersOnlyOnceItIsLetGo()
    {
        var servo = Resting(0);
        servo.SendPulse(Bare.PulseAt(35));
        using var givingUp = new CancellationTokenSource();

        var hung = servo.HangRead();
        bool wasReachedBeforeTheRead = hung.Reached.IsCompleted;
        var read = servo.ReadVoltsAsync(givingUp.Token);
        await Task.WhenAny(hung.Reached, Task.Delay(Patience));
        await givingUp.CancelAsync();
        _clock.Advance(OnePass * 4);

        Assert.That(wasReachedBeforeTheRead, Is.False);
        Assert.That(hung.Reached.IsCompleted, Is.True);
        Assert.That(read.IsCompleted, Is.False);
        Assert.That(servo.AnsweredReads, Is.Zero);

        hung.LetGo();
        Assert.That(await read.WaitAsync(Patience), Is.EqualTo(2.2917).Within(0.001));
        Assert.That(await VoltsAsync(servo), Is.EqualTo(2.2917).Within(0.001));
    }

    /// <summary>
    /// A pulse or a stop that hangs blocks its caller until the test lets it go. It is counted as it is told, the motor
    /// keeps its old pulse meanwhile, and the next call doesn't hang.
    /// </summary>
    [TestCase(false, 2, 0)]
    [TestCase(true, 1, 1)]
    public async Task AHungPulseCall_BlocksItsCallerUntilItIsLetGo(bool isStop, int writes, int stops)
    {
        var servo = Resting(0);
        servo.SendPulse(Bare.PulseAt(10));
        var hung = servo.HangWrite();
        bool wasReachedBeforeTheCall = hung.Reached.IsCompleted;

        var call = Task.Run(() => Act(servo, isStop));
        await Task.WhenAny(hung.Reached, Task.Delay(Patience));

        Assert.That(wasReachedBeforeTheCall, Is.False);
        Assert.That(hung.Reached.IsCompleted, Is.True);
        Assert.That(call.IsCompleted, Is.False);
        Assert.That(servo.Pulse, Is.EqualTo(Bare.PulseAt(10)));
        Assert.That((servo.Writes.Count, servo.Stops), Is.EqualTo((writes, stops)));

        hung.LetGo();
        await call.WaitAsync(Patience);
        Assert.That(servo.Pulse, Is.EqualTo(isStop ? null : Bare.PulseAt(35)));
        Assert.That(() => Task.Run(() => Act(servo, isStop)).WaitAsync(Patience), Throws.Nothing);
    }

    /// <summary>A caller that has already given up gets no reading, and its read isn't counted.</summary>
    [Test]
    public void AReadAlreadyGivenUpOn_IsCancelled()
    {
        var servo = Resting(7);

        Assert.That(() => servo.ReadVoltsAsync(new CancellationToken(canceled: true)),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(servo.AnsweredReads, Is.Zero);
    }

    /// <summary>
    /// While its writes fail, every pulse and every stop throws and the motor keeps the pulse it had, until it is
    /// mended.
    /// </summary>
    [Test]
    public void AMotorWhoseWritesFail_KeepsTheOldPulse_UntilItIsMended()
    {
        var servo = Resting(0);
        servo.SendPulse(Bare.PulseAt(10));

        servo.FailWrites();
        Assert.That(() => servo.SendPulse(Bare.PulseAt(35)), Throws.TypeOf<IOException>());
        Assert.That(() => servo.SendPulse(Bare.PulseAt(35)), Throws.TypeOf<IOException>());
        Assert.That(servo.StopPulse, Throws.TypeOf<IOException>());
        Assert.That(servo.Pulse, Is.EqualTo(Bare.PulseAt(10)));

        servo.Mend();
        Assert.That(servo.StopPulse, Throws.Nothing);
        Assert.That(servo.Pulse, Is.Null);
    }

    /// <summary>
    /// While only its pulses fail, each one throws and leaves the motor on its old pulse, and a stop still works.
    /// </summary>
    [Test]
    public void AMotorWhosePulsesFail_CanStillBeStopped()
    {
        var servo = Resting(0);
        servo.SendPulse(Bare.PulseAt(10));

        servo.FailPulses();
        Assert.That(() => servo.SendPulse(Bare.PulseAt(35)), Throws.TypeOf<IOException>());
        Assert.That(servo.Pulse, Is.EqualTo(Bare.PulseAt(10)));

        Assert.That(servo.StopPulse, Throws.Nothing);
        Assert.That(servo.Pulse, Is.Null);

        servo.Mend();
        Assert.That(() => servo.SendPulse(Bare.PulseAt(35)), Throws.Nothing);
    }

    /// <summary>
    /// Every pulse the motor is sent is kept in order, one that failed too, and a stop is none of them.
    /// </summary>
    [Test]
    public void ItsWrites_AreEveryPulseItWasSent()
    {
        var servo = Resting(0);

        servo.SendPulse(Bare.PulseAt(10));
        servo.StopPulse();
        servo.FailWrites();
        Assert.That(() => servo.SendPulse(Bare.PulseAt(20)), Throws.TypeOf<IOException>());

        Assert.That(servo.Writes, Is.EqualTo(new[] { Bare.PulseAt(10), Bare.PulseAt(20) }));
    }

    /// <summary>Every stop is counted, one with nothing running and one that failed too, and a pulse isn't.</summary>
    [Test]
    public void ItsStops_AreEveryStopItWasTold()
    {
        var servo = Resting(0);

        servo.StopPulse();
        servo.SendPulse(Bare.PulseAt(10));
        servo.StopPulse();
        servo.FailWrites();
        Assert.That(servo.StopPulse, Throws.TypeOf<IOException>());

        Assert.That(servo.Stops, Is.EqualTo(3));
    }

    /// <summary>
    /// A read counts once it is answered, by volts or by a refusal, and one that hangs once it is let go.
    /// </summary>
    [Test]
    public async Task ItsAnsweredReads_AreThoseAnsweredByVoltsOrARefusal()
    {
        var servo = Resting(7);

        await VoltsAsync(servo);
        servo.FailReads();
        Assert.That(() => VoltsAsync(servo), Throws.TypeOf<IOException>());
        servo.Mend();
        Assert.That(servo.AnsweredReads, Is.EqualTo(2));

        var hung = servo.HangRead();
        var read = VoltsAsync(servo);
        Assert.That(servo.AnsweredReads, Is.EqualTo(2));
        hung.LetGo();
        await read;
        Assert.That(servo.AnsweredReads, Is.EqualTo(3));
    }

    /// <summary>A bare motor resting this many degrees from home.</summary>
    private PretendServo Resting(double degrees) => new(_clock, Bare, degrees);

    /// <summary>Stops the motor, or sends it a pulse for 35 degrees.</summary>
    private static void Act(PretendServo servo, bool isStop)
    {
        if (isStop) servo.StopPulse();
        else servo.SendPulse(Bare.PulseAt(35));
    }

    /// <summary>One reading of the motor's wire.</summary>
    private static Task<double> VoltsAsync(PretendServo servo) =>
        servo.ReadVoltsAsync(CancellationToken.None).WaitAsync(Patience);

    /// <summary>The angle that one reading of a bare motor's wire means.</summary>
    private static async Task<double> DegreesReadAsync(PretendServo servo) =>
        Bare.TryReadDegrees(await VoltsAsync(servo), out double degrees) ? degrees : double.NaN;
}
