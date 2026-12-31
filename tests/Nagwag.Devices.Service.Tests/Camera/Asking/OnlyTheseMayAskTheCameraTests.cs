using System.Reflection;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Camera.Trials;
using Nagwag.Devices.Service.Control.Lights;
using Nagwag.Devices.Service.Control.Work;
using Nagwag.Devices.Service.FastPhotos;
using Nagwag.Devices.Service.FastPhotos.Keeping;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Fitting;
using Nagwag.Devices.Service.Hosting.Fitting.Checking;
using Nagwag.Devices.Service.Hosting.Fitting.Opening;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Tests.Camera.Asking.CaughtCases;
using Nagwag.Devices.Service.Tests.Camera.Asking.CaughtCases.Open;
using Nagwag.Devices.Service.Tests.Scanning;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Tests.Camera.Asking;

/// <summary>
/// A new way to a photo is never opened unseen: every type of the service that holds something a photo can be had from
/// stands in this list. Whoever adds one asks first whether it could take the photo meant for a movement. A type that
/// asks the container for the camera in the middle of its work is out of the scan's reach.
/// </summary>
public sealed class OnlyTheseMayAskTheCameraTests
{
    /// <summary>What a photo can be had from.</summary>
    private static readonly Type[] WaysToAPhoto =
    [
        typeof(ICamera), typeof(IProvesAgain), typeof(CameraDriver), typeof(ICameraHardware), typeof(CameraPictures),
        typeof(SceneReads), typeof(CameraTrials), typeof(CameraTools), typeof(ICameraFeedPort), typeof(RpicamFeedPort),
        typeof(ICameraFeed), typeof(IStaysOpen), typeof(IOpenCamera), typeof(WatchedCamera), typeof(SlowedPhotos)
    ];

    /// <summary>
    /// Every type of the service that holds one: those that take photos or prove the camera, those that turn the head,
    /// read the light, hear of a failure or check the camera as the service starts, and those that put the service
    /// together.
    /// </summary>
    private static readonly Type[] MayAsk =
    [
        typeof(CameraPictures), typeof(CameraTools), typeof(CameraTrials),
        typeof(HeadTools), typeof(HeadTurns), typeof(SceneReads), typeof(ControllerLights), typeof(PartCalls),
        typeof(CameraOptionsValidator), typeof(CameraKindValidator), typeof(MovementPhotoValidator),
        typeof(CameraInputs), typeof(CameraComposition), typeof(DeviceHostBuilder), typeof(FittedCamera),
        typeof(FittedFeed), typeof(FittedParts), typeof(FittedWatch), typeof(WatchedCamera), typeof(SlowedPhotos),
        typeof(WatchLoop)
    ];

    /// <summary>
    /// The list and the service agree, so a new type that holds one is named here on purpose or not at all.
    /// </summary>
    [Test]
    public void OnlyTheseMayAskTheCamera() =>
        Assert.That(HolderScan.HoldersOf(typeof(CameraTools).Assembly, WaysToAPhoto), Is.EquivalentTo(MayAsk));

    /// <summary>
    /// The scan finds each way to hold one, by a type that does nothing else, and passes over a logger.
    /// </summary>
    [Test]
    public void TheScan_CatchesEachWayToHoldOne_AndPassesOverALogger()
    {
        var found = HolderScan.HoldersOf(Assembly.GetExecutingAssembly(), WaysToAPhoto);

        Assert.Multiple(() =>
        {
            Assert.That(found, Does.Contain(typeof(TakesOnlyPictures)), "a constructor's parameter");
            Assert.That(found, Does.Contain(typeof(KeepsACamera)), "a field");
            Assert.That(found, Does.Contain(typeof(MakesACamera)), "a function that gives one");
            Assert.That(found, Does.Contain(typeof(KeepsACameraInALambda)), "what a lambda keeps");
            Assert.That(found, Does.Contain(typeof(ProvesAgain)), "being one itself");
            Assert.That(found, Does.Contain(typeof(ReadsAnOpenCamera)), "an open camera's pictures");
            Assert.That(found, Does.Contain(typeof(OpensTheCamera)), "the way to hold a camera open");
            Assert.That(found, Does.Contain(typeof(KeepsAnOpenCamera)), "a hold on an open camera");
            Assert.That(found, Has.No.Member(typeof(LogsForTheTrials)), "a logger");
        });
    }
}
