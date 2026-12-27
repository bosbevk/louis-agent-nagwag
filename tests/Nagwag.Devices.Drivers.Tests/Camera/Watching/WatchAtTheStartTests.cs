using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Drivers.Tests.Camera.Watching;

/// <summary>
/// The watch comes before the driver's first photo, the start's own too. With no watch there is no photo at all, and
/// until its first round is over the camera isn't opened.
/// </summary>
public sealed class WatchAtTheStartTests
{
    /// <summary>
    /// A watch that can't start leaves the camera unproved: no still was taken, nothing was opened, and whoever asks
    /// for a photo hears why.
    /// </summary>
    [Test]
    public async Task AWatchThatCantStart_MeansNoPhotoAtAll()
    {
        // One that was stopped before throws as it is started.
        var camera = new WatchedCamera();
        await camera.Watch.StopAsync();

        var qualification = await CameraBench.OutcomeOfAsync(camera.Driver.QualifyAsync(CancellationToken.None));
        var photo = await CameraBench.OutcomeOfAsync(camera.AskForAPhotoAsync());
        var module = await camera.ModuleAsync();
        camera.Clock.Advance(TimeSpan.FromMinutes(11));
        await camera.Driver.TakeTrialAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(qualification, CameraBench.FailedAsTheModule(PartReason.HeatUnread));
            Assert.That(photo, CameraBench.FailedAsTheModule(PartReason.HeatUnread));
            Assert.That(module, Is.EqualTo(
                new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.HeatUnread)));
            Assert.That((camera.Stills.StillsStarted, camera.Port.Openings), Is.EqualTo((0, 0)),
                "stills taken and openings, eleven minutes later too");
        });
    }

    /// <summary>
    /// The start's photo comes while the first read of the Pi still hangs. It is one single still, and the camera is
    /// slowed until that round is over, and well from then on.
    /// </summary>
    [Test]
    public async Task AStartBeforeTheFirstRoundIsOver_OpensNothing()
    {
        var camera = new WatchedCamera();
        var firstRead = camera.Pi.HangRead();

        var qualification = await CameraBench.OutcomeOfAsync(camera.Driver.QualifyAsync(CancellationToken.None));
        var before = await camera.ModuleAsync();
        firstRead.LetGo();
        await camera.AssertRoundEndsAsync();

        Assert.That(qualification, Is.Null);
        Assert.That((camera.Stills.StillsStarted, camera.Port.Openings), Is.EqualTo((1, 0)));
        Assert.That(before, Is.EqualTo(
            new PartHealth(DevicePart.CameraModule, PartCondition.Degraded, PartReason.HeatUnread)));
        Assert.That(await camera.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
    }

    /// <summary>
    /// The driver was stopped before it was ever asked to qualify. It says that it was stopped, and not that its heat
    /// can't be watched.
    /// </summary>
    [Test]
    public async Task AStoppedDriver_IsRefusedForItsStop()
    {
        var camera = new WatchedCamera();
        await camera.Driver.StopAsync(CancellationToken.None);

        Assert.That(await CameraBench.OutcomeOfAsync(camera.Driver.QualifyAsync(CancellationToken.None)),
            CameraBench.FailedAsTheModule(PartReason.ProtectionLockout));
        Assert.That(camera.Pi.StartedReads, Is.Zero);
    }
}
