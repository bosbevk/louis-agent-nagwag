using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Kept;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Kept;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.FastPhotos.StayingOn;

/// <summary>
/// The whole service with a camera that stays on: it is open with nobody noticed and nobody asking, and a sign still
/// decides which of its photos are kept.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class StaysOnTests
{
    private CameraScenario _scenario = null!;

    /// <summary>The pretend camera of this service.</summary>
    private PretendCamera Camera => (PretendCamera)_scenario.Camera;

    /// <summary>A started service that keeps its camera on, with nobody there.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _scenario = CameraScenario.WithFastPhotos("--CameraFeed:AlwaysOn=True", "--Bench:PicturesInWatching=True");
        await _scenario.StartInDetectionAsync();
        await ControllerRig.UntilAsync(() =>
        {
            _scenario.Clock.Advance(TimeSpan.FromSeconds(0.5));
            return Camera.Openings == 1;
        }, "the open camera");
    }

    /// <summary>Stops the service.</summary>
    [TearDown]
    public async Task TearDown() => await _scenario.DisposeAsync();

    /// <summary>
    /// With nobody noticed the camera stays open and not one photo is kept. Once somebody is noticed and a program
    /// asks, its photos are kept, with no second opening.
    /// </summary>
    [Test]
    public async Task WithNobodyNoticed_ItStaysOpen_AndKeepsNoPhoto()
    {
        _scenario.Presence.Sense(new PresenceReading(new RadarReading(false, 0), new HeatReading(false)));
        await _scenario.PassTimeAsync(TimeSpan.FromSeconds(60));
        var openedBefore = (Camera.Openings, Camera.Closings);
        var keptBefore = _scenario.KeptPhotos.ReadAfter(null, 4);

        _scenario.Presence.Sense(new PresenceReading(new RadarReading(true, 4), new HeatReading(false)));
        KeptGroup kept;
        var looks = 0;
        do
        {
            await _scenario.Client.CallToolAsync(DeviceTool.CameraWatch.Wire());
            await _scenario.PassTimeAsync(TimeSpan.FromSeconds(0.5));
            kept = _scenario.KeptPhotos.ReadAfter(null, 1);
        } while (kept is { Pictures.Count: 0, FirstHeld: null } && ++looks < 200);

        // Its strip is drawn in real time, so the clock stands still meanwhile, or the time for it would run out.
        await ControllerRig.UntilAsync(
            () => (kept = _scenario.KeptPhotos.ReadAfter(null, 1)).Pictures.Count > 0, "the kept photo");

        // A photo that was taken in and lost again would be told as a gap.
        Assert.That(KeptScene.PlacesIn(keptBefore), Is.Empty);
        Assert.That(KeptScene.GapsIn(keptBefore), Is.Empty);
        Assert.That(kept.Pictures, Has.Count.EqualTo(1));
        Assert.That(openedBefore, Is.EqualTo((1, 0)));
        Assert.That((Camera.Openings, Camera.Closings), Is.EqualTo((1, 0)));
    }

    /// <summary>A single photo is the open camera's own next one, and closes nothing.</summary>
    [Test]
    public async Task ASinglePhoto_ComesFromTheOpenCamera()
    {
        var asked = _scenario.Client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire()).AsTask();
        await ControllerRig.UntilAsync(() =>
        {
            _scenario.Clock.Advance(TimeSpan.FromSeconds(0.1));
            return asked.IsCompleted;
        }, "the photo");

        Assert.That((await asked).IsError, Is.Not.True);
        Assert.That((Camera.Requests.Count, Camera.Closings), Is.EqualTo((0, 0)));
    }

    /// <summary>A state that allows no photos leaves the camera open.</summary>
    [Test]
    public async Task AStateThatAllowsNoPhotos_LeavesItOpen()
    {
        _scenario.States.TryChange(StateInput.RequiredLost(afterFirstCheck: true), out _);
        _scenario.States.TryChange(StateInput.FaultCleared(), out _);
        Assert.That(_scenario.States.Current, Is.EqualTo(OperatingState.Boot));

        await _scenario.PassTimeAsync(TimeSpan.FromSeconds(8));

        Assert.That((Camera.Openings, Camera.Closings), Is.EqualTo((1, 0)));
    }

    /// <summary>A camera that gets too warm closes, and stays closed once it is cool again.</summary>
    [Test]
    public async Task ACameraThatGotTooWarm_Closes_AndIsNotOpenedAtOnce()
    {
        Camera.Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Degraded, PartReason.Overheated));
        await ControllerRig.UntilAsync(() =>
        {
            _scenario.Clock.Advance(TimeSpan.FromSeconds(0.5));
            return Camera.Closings == 1 && _scenario.CameraModule is PartCondition.Degraded;
        }, "the closing");
        await _scenario.PassTimeAsync(TimeSpan.FromSeconds(2));

        Camera.Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Ok, null));
        await ControllerRig.UntilAsync(() =>
        {
            _scenario.Clock.Advance(TimeSpan.FromSeconds(0.5));
            return _scenario.CameraModule is PartCondition.Ok;
        }, "the cool camera");
        await _scenario.PassTimeAsync(TimeSpan.FromSeconds(30));

        Assert.That(Camera.Openings, Is.EqualTo(1));
    }
}
