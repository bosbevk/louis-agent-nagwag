using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Telling;

/// <summary>
/// The camera's chip has a number only while the camera is used, so it mostly has none. What is told then says whether
/// that is well: a camera that may be on is never said to rest.
/// </summary>
public sealed class CameraWithoutANumberTests
{
    /// <summary>
    /// A photo's number stands for 32 seconds with its own age, though the time of day was set back meanwhile. A tick
    /// later only a camera that was seen off rests. One whose switch can't be read doesn't, nor one that is still on.
    /// </summary>
    [TestCase(CameraPowerStatus.Off, MissingTemperature.Resting)]
    [TestCase(CameraPowerStatus.NotKnown, MissingTemperature.Unreadable)]
    [TestCase(CameraPowerStatus.On, MissingTemperature.Unreadable)]
    public void ANumber_StandsFor32Seconds(CameraPowerStatus power, MissingTemperature then)
    {
        var told = ToldWarmth.BesideACoolPi();
        told.TakePhoto(44);
        told.Clock.Jump(TimeSpan.FromHours(-1));
        told.Clock.Advance(TimeSpan.FromSeconds(20));
        var atTwenty = told.CameraChip;
        told.Look(power);
        told.Clock.Advance(TimeSpan.FromSeconds(12));
        var atItsAge = told.CameraChip;
        told.Clock.Advance(WatchBench.OneTick);

        Assert.That(atTwenty, Is.EqualTo(new ToldWarmth.Chip(44, TimeSpan.FromSeconds(20), null)));
        Assert.That(atItsAge, Is.EqualTo(new ToldWarmth.Chip(44, TimeSpan.FromSeconds(32), null)));
        Assert.That(told.CameraChip, Is.EqualTo(Without(then)));
    }

    /// <summary>
    /// Before anybody has looked at a camera that was never used it is too early to say. The first look says it all.
    /// </summary>
    [TestCase(CameraPowerStatus.Off, MissingTemperature.Resting)]
    [TestCase(CameraPowerStatus.NotKnown, MissingTemperature.Unreadable)]
    public void BeforeTheFirstLook_ItIsTooEarly(CameraPowerStatus power, MissingTemperature then)
    {
        var told = ToldWarmth.BesideACoolPi();
        var before = told.CameraChip;
        told.Look(power);

        Assert.That(before, Is.EqualTo(Without(MissingTemperature.NotReadYet)));
        Assert.That(told.CameraChip, Is.EqualTo(Without(then)));
    }

    /// <summary>
    /// After an hour of rest a photo is under way. Its number is on its way, which is no fault, and then it is there.
    /// </summary>
    [Test]
    public void APhotoUnderWay_IsTooEarly_UntilItsNumberComes()
    {
        var told = ToldWarmth.BesideACoolPi();
        told.TakePhoto(44);
        told.Clock.Advance(TimeSpan.FromHours(1));
        told.Look(CameraPowerStatus.Off);
        var atRest = told.CameraChip;

        told.Heat.BeginProgram();
        var underWay = told.CameraChip;
        told.Heat.JudgeCamera(41);

        Assert.That(atRest, Is.EqualTo(Without(MissingTemperature.Resting)));
        Assert.That(underWay, Is.EqualTo(Without(MissingTemperature.NotReadYet)));
        Assert.That(told.CameraChip, Is.EqualTo(new ToldWarmth.Chip(41, TimeSpan.Zero, null)));
    }

    /// <summary>
    /// A photo that failed had said 50 first, which stops the camera. So that number stands beside the stop.
    /// </summary>
    [Test]
    public void AFailedPhotosNumber_StandsBesideTheStopItBrought()
    {
        var told = ToldWarmth.BesideACoolPi();
        told.FailAPhoto(50);

        Assert.That(told.CameraChip, Is.EqualTo(new ToldWarmth.Chip(50, TimeSpan.Zero, null)));
        Assert.That((told.Camera?.Stage, told.Camera?.Reason),
            Is.EqualTo(((WarmthStage?)WarmthStage.Stopped, (PartReason?)PartReason.Overheated)));
    }

    /// <summary>
    /// A camera at rest took a photo that failed and said nothing. It may still be on, so it rests again only once a
    /// new look has seen it off. A look the photo came in between of hasn't.
    /// </summary>
    [Test]
    public void AfterAPhotoThatSaidNothing_OnlyANewLookSaysThatItRests()
    {
        var told = ToldWarmth.BesideACoolPi();
        told.Look(CameraPowerStatus.Off);
        var look = told.Heat.BeginLook();
        told.FailAPhoto(celsius: null);
        var after = told.CameraChip;
        told.Heat.TakeLook(look, CameraPowerStatus.Off, holdsAChild: false);
        var afterTheOldLook = told.CameraChip;
        told.Look(CameraPowerStatus.Off);

        Assert.That(after, Is.EqualTo(Without(MissingTemperature.Unreadable)));
        Assert.That(afterTheOldLook, Is.EqualTo(Without(MissingTemperature.Unreadable)));
        Assert.That(told.CameraChip, Is.EqualTo(Without(MissingTemperature.Resting)));
    }

    /// <summary>
    /// A failed photo that said nothing leaves the last number standing. One that came without a number takes the old
    /// cool one with it, though the camera's program is still there, and only a look that sees it off says it rests.
    /// </summary>
    [Test]
    public void APhotoWithoutANumber_TakesTheOldOneWithIt()
    {
        var told = ToldWarmth.BesideACoolPi();
        told.TakePhoto(44);
        told.Clock.Advance(TimeSpan.FromSeconds(10));
        told.FailAPhoto(celsius: null);
        var afterTheFailedOne = told.CameraChip;
        told.Heat.BeginProgram();
        told.Heat.JudgeCamera(null);
        var stillThere = told.CameraChip;
        told.Heat.EndProgram();
        told.Look(CameraPowerStatus.Off);

        Assert.That(afterTheFailedOne, Is.EqualTo(new ToldWarmth.Chip(44, TimeSpan.FromSeconds(10), null)));
        Assert.That(stillThere, Is.EqualTo(Without(MissingTemperature.Unreadable)));
        Assert.That(told.CameraChip, Is.EqualTo(Without(MissingTemperature.Resting)));
    }

    /// <summary>A chip with no number, for this reason.</summary>
    private static ToldWarmth.Chip Without(MissingTemperature missing) => new(null, null, missing);
}
