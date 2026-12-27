using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Watching;

/// <summary>
/// The camera's driver has its heat watched by itself, with no service there. An open camera beside a Pi that got too
/// hot is closed for it, whatever photo is under way.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class WatchedByItsDriverTests
{
    /// <summary>The module's health while it is too hot for any photo.</summary>
    private static readonly PartHealth TooHot =
        new(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.Overheated);

    /// <summary>
    /// The camera is open and nobody asks for anything. The Pi goes to 75, and at the round that reads it the camera
    /// closes, and says why.
    /// </summary>
    [Test]
    public async Task ThePiGetsTooHot_AndTheOpenCameraCloses()
    {
        var (camera, _) = await WatchedCamera.OpenAsync();
        await camera.RunOnToJustBeforeTheNextRoundAsync();
        camera.Pi.Show(75);

        await camera.GoThroughTheNextRoundAsync();
        await camera.AssertClosesNowAsync();

        Assert.That(await camera.ModuleAsync(), Is.EqualTo(TooHot));
    }

    /// <summary>
    /// Somebody waits for a picture of the open camera, which sends none, as the Pi goes to 75. The camera closes, and
    /// that caller hears that it is too hot.
    /// </summary>
    [Test]
    public async Task APictureThatHangs_DoesntHoldUpTheClosing()
    {
        var (camera, feed) = await WatchedCamera.OpenAsync();
        await camera.RunOnToJustBeforeTheNextRoundAsync();
        feed.GoQuiet();
        var photo = camera.AskForAPhotoAsync();
        camera.Pi.Show(75);

        await camera.GoThroughTheNextRoundAsync();
        await camera.AssertClosesNowAsync();

        Assert.That(await CameraBench.OutcomeOfAsync(photo), CameraBench.FailedAsTheModule(PartReason.Overheated));
        Assert.That(await camera.ModuleAsync(), Is.EqualTo(TooHot));
    }

    /// <summary>
    /// A single photo hangs in a camera that is too warm to open, and heeds no call-off. The Pi goes to 75, and that
    /// is decided while the photo still hangs.
    /// </summary>
    [Test]
    public async Task ASinglePhotoThatHangs_DoesntHoldUpTheWatch()
    {
        var camera = await WatchedCamera.QualifiedAsync();
        camera.Pi.Show(70);
        await camera.GoThroughTheNextRoundAsync();

        // The start's photo came half a second in, and one so warm rests 10 seconds between two.
        camera.Clock.Advance(FeedBench.Pace);
        var held = camera.Stills.HoldPastItsCallOff();
        var photo = camera.AskForAPhotoAsync();
        await CameraBench.ReachedAsync(held);

        camera.Pi.Show(75);
        await camera.GoThroughTheNextRoundAsync();
        var module = await camera.ModuleAsync();
        bool hangsStill = !photo.IsCompleted;
        held.Release();
        await CameraBench.OutcomeOfAsync(photo);

        Assert.That((module, hangsStill), Is.EqualTo((TooHot, true)));
    }
}
