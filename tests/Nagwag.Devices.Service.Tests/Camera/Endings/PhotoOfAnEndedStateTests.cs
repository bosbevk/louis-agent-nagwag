using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Tests.Camera.Trials;

namespace Nagwag.Devices.Service.Tests.Camera.Endings;

/// <summary>
/// A photo whose state ends while its program runs on keeps the camera until that program is gone, over the real
/// camera's driver, so the Eye's own work never starts a second program beside it.
/// </summary>
public sealed class PhotoOfAnEndedStateTests
{
    /// <summary>
    /// The Eye's own look at the light waits three seconds for a photo of the state before it. It answers once that
    /// photo's program has gone, and starts none of its own.
    /// </summary>
    [Test]
    public async Task TheEyesOwnLook_WaitsForAPhotoThatRunsOn()
    {
        using var rig = await TrialRig.WorkingAsync();
        rig.Enter(OperatingState.Watching);
        var held = rig.Hardware.HoldPastItsCallOff();
        var before = rig.Hardware.StillsStarted;
        var photo = rig.AskForAPictureAsync();
        await TrialRig.UntilAsync(() => held.Reached.IsCompleted, "The photo");

        // The state the photo was let in under ends here, which calls the photo off.
        rig.Enter(OperatingState.Alert);
        var look = rig.LookAtTheLightAsync();
        rig.Clock.Advance(TimeSpan.FromSeconds(3));
        await TrialRig.WaitAMomentAsync();
        var startedWhileItRan = rig.Hardware.StillsStarted - before;
        var freeWhileItRan = rig.CameraIsFree();
        var answeredWhileItRan = look.IsCompleted;
        held.Release();
        var light = await look.WaitAsync(TrialRig.Patience);
        await photo;

        Assert.Multiple(() =>
        {
            Assert.That(startedWhileItRan, Is.EqualTo(1), "a second program was started beside the photo's");
            Assert.That(freeWhileItRan, Is.False, "the camera was let go while the photo's program ran");
            Assert.That(answeredWhileItRan, Is.False, "the look didn't wait for the photo's program");
            Assert.That(rig.Hardware.StillsStarted - before, Is.EqualTo(1));
            Assert.That(light, Is.EqualTo(SceneLight.Unknown));
        });
    }
}
