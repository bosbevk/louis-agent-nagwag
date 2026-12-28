using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Telling;

/// <summary>
/// From when to when there were no photos because of the heat, told while it lasts and long after it is over.
/// </summary>
public sealed class LastStopTests
{
    /// <summary>
    /// The Pi's chip is read too hot once. The stop is told with its beginning 20 minutes into it, and with its end an
    /// hour after the photo that ended it. The next one takes its place.
    /// </summary>
    [Test]
    public void AStop_HasItsBeginning_AndThenItsEnd()
    {
        var told = ToldWarmth.BesideACoolPi();
        told.Clock.Advance(TimeSpan.FromSeconds(5));
        var before = told.Camera?.LastStop;

        var beganAt = StopByThePi(told);
        told.Look(CameraPowerStatus.Off);
        told.Clock.Advance(TimeSpan.FromMinutes(20));
        var during = told.Camera;

        told.TakePhoto(40);
        var endedAt = told.Clock.GetUtcNow();
        told.Clock.Advance(TimeSpan.FromHours(1));
        var after = told.Camera?.LastStop;
        var nextBeganAt = StopByThePi(told);

        Assert.That(before, Is.Null);
        Assert.That((during?.Stage, during?.Reason, during?.LastStop), Is.EqualTo(((WarmthStage?)WarmthStage.Stopped,
            (PartReason?)PartReason.Overheated, (CameraStop?)new CameraStop(beganAt, null))));
        Assert.That(after, Is.EqualTo(new CameraStop(beganAt, endedAt)));
        Assert.That(told.Camera?.LastStop, Is.EqualTo(new CameraStop(nextBeganAt, null)));
    }

    /// <summary>
    /// A photo came without a number, and then the Pi's last one gets too old, which only a question for the stage
    /// finds out. The stop begins there and then. The Pi is read too hot after that, with no photo between, and it is
    /// one stop still, told with what it is stopped for now, until the photo that ends it.
    /// </summary>
    [Test]
    public void BothLost_AndThenTooHot_IsOneStop()
    {
        var told = ToldWarmth.BesideACoolPi();
        told.TakePhoto(celsius: null);
        told.Pi.StopAnswering();
        told.Clock.Advance(TimeSpan.FromSeconds(32));
        var justBefore = told.Camera;
        told.Clock.Advance(WatchBench.OneTick);
        Assert.That(told.Heat.JudgeNow(), Is.EqualTo(HeatStage.BothLost), "both are lost first");
        var beganAt = told.Clock.GetUtcNow();

        told.Clock.Advance(TimeSpan.FromSeconds(4));
        var unread = told.Camera;
        StopByThePi(told);
        var tooHot = told.Camera;
        told.Look(CameraPowerStatus.Off);
        told.Clock.Advance(HeatLimits.RestAfterStop);
        told.TakePhoto(40);

        var begun = new CameraStop(beganAt, null);
        Assert.That((justBefore?.Stage, justBefore?.LastStop),
            Is.EqualTo(((WarmthStage?)WarmthStage.Slowed, (CameraStop?)null)));
        Assert.That((unread?.Stage, unread?.Reason, unread?.LastStop), Is.EqualTo(((WarmthStage?)WarmthStage.Stopped,
            (PartReason?)PartReason.HeatUnread, (CameraStop?)begun)));
        Assert.That((tooHot?.Stage, tooHot?.Reason, tooHot?.LastStop), Is.EqualTo(((WarmthStage?)WarmthStage.Stopped,
            (PartReason?)PartReason.Overheated, (CameraStop?)begun)));
        Assert.That(told.Camera?.LastStop, Is.EqualTo(begun with { EndedAtUtc = told.Clock.GetUtcNow() }));
    }

    /// <summary>
    /// A camera that isn't stopped was seen off, and then its switch can't be read. After 32 seconds of that it still
    /// counts as seen, and a tick later nobody can see whether it is off. A look that finds it on can see that well.
    /// </summary>
    [Test]
    public void ASwitchThatCantBeRead_LeavesTheCameraUnseen()
    {
        var told = ToldWarmth.BesideACoolPi();
        told.Look(CameraPowerStatus.Off);
        told.LetTheSwitchGoUnread();
        var atItsAge = (told.Camera?.SeesTheCameraOff, told.CameraChip.Missing);
        told.Clock.Advance(WatchBench.OneTick);
        var unseen = (told.Camera?.SeesTheCameraOff, told.CameraChip.Missing);
        told.Look(CameraPowerStatus.On);

        Assert.That(atItsAge, Is.EqualTo(((bool?)true, (MissingTemperature?)MissingTemperature.Resting)));
        Assert.That(unseen, Is.EqualTo(((bool?)false, (MissingTemperature?)MissingTemperature.Unreadable)));
        Assert.That(told.Camera?.SeesTheCameraOff, Is.True, "a camera that is on");
    }

    /// <summary>
    /// A photo comes in between of every look for 40 seconds, so none of them says whether the camera is off now. Each
    /// has read its switch all the same.
    /// </summary>
    [Test]
    public void ALookAPhotoCameInBetweenOf_StillReadTheSwitch()
    {
        var told = ToldWarmth.BesideACoolPi();
        told.Look(CameraPowerStatus.Off);
        for (var round = 0; round < 4; round++)
        {
            told.Clock.Advance(TimeSpan.FromSeconds(10));
            var look = told.Heat.BeginLook();
            told.TakePhoto(40);
            told.Heat.TakeLook(look, CameraPowerStatus.On, holdsAChild: false);
        }

        Assert.That(told.Camera?.SeesTheCameraOff, Is.True);
    }

    /// <summary>
    /// A stopped camera whose switch misses one look in every five minutes never rests its ten, so it is told as unseen
    /// for as long as that goes on, and until ten minutes of rest after the last miss are done. A photo that begins
    /// then ends that rest, and it counts, though no look saw it done.
    /// </summary>
    [Test]
    public void ASwitchThatFailsNowAndThen_LeavesAStoppedCameraUnseen([Values] bool isSeenByALook)
    {
        var told = ToldWarmth.BesideACoolPi();
        StopByThePi(told);
        told.Look(CameraPowerStatus.Off);
        var seen = new List<bool?>();

        // Half an hour of a look every 10 seconds, the first of each 30 a miss. The last miss is 151.
        for (var look = 1; look <= 180; look++)
            LookAfter10Seconds(look % 30 == 1 ? CameraPowerStatus.NotKnown : CameraPowerStatus.Off);

        // The rest began anew with look 152, so it is 10 seconds short at 211 and done at 212.
        for (var look = 181; look <= 211; look++) LookAfter10Seconds(CameraPowerStatus.Off);
        var shortOfItsRest = seen.ToArray();
        if (isSeenByALook) LookAfter10Seconds(CameraPowerStatus.Off);
        else
        {
            told.Clock.Advance(TimeSpan.FromSeconds(10));
            told.Heat.BeginProgram();
        }

        Assert.That(shortOfItsRest, Is.All.False);
        Assert.That(told.Camera?.SeesTheCameraOff, Is.True, "ten minutes of rest after the last miss");

        // Lets the clock go on, looks once, and keeps what is told then.
        void LookAfter10Seconds(CameraPowerStatus power)
        {
            told.Clock.Advance(TimeSpan.FromSeconds(10));
            told.Look(power);
            seen.Add(told.Camera?.SeesTheCameraOff);
        }
    }

    /// <summary>Has the Pi's chip read too hot now, and cool again at once, and gives the time of day it is.</summary>
    private static DateTimeOffset StopByThePi(ToldWarmth told)
    {
        told.Pi.Say(75);
        told.Pi.Say(40);
        return told.Clock.GetUtcNow();
    }
}
