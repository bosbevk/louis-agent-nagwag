using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Light;

/// <summary>
/// A look at the scene's light never takes a still, since this camera can't judge one, so it can neither warm the
/// camera nor find out that it broke. It only says what is known by then.
/// </summary>
public sealed class LookAtTheLightTests
{
    /// <summary>
    /// A camera that works normally and one that is slowed by the heat each answer that they can't judge, and start no
    /// still and no opening for it.
    /// </summary>
    [Test]
    public async Task ALookAtTheLight_TakesNoStill([Values] bool isSlowed)
    {
        var bench = await FeedBench.RestingAsync();
        if (isSlowed) bench.Pi.Say(70);
        var expected = isSlowed
            ? new PartHealth(DevicePart.CameraModule, PartCondition.Degraded, PartReason.Overheated)
            : PartHealth.Ok(DevicePart.CameraModule);
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(expected), "the camera isn't as this case needs it");

        var look = bench.Driver.ReadSceneLightAsync(CancellationToken.None);
        var heard = await CameraBench.OutcomeOfAsync(look);

        Assert.That(heard, Is.Null);
        Assert.That(await look, Is.EqualTo(SceneLight.Unknown));
        Assert.That((bench.Stills.StillsStarted, bench.Port.Openings), Is.EqualTo((0, 1)), "the start's opening alone");
    }

    /// <summary>
    /// The camera broke after its start's photo, and nobody knows yet: a look answers as ever and the health still says
    /// ok. The next photo finds it, and from then on a look fails for that same reason, still without a still.
    /// </summary>
    [Test]
    public async Task ACameraThatBrokeSinceItsLastPhoto_IsFoundByTheNextPhoto_AndThenFailsTheLook()
    {
        var bench = await CameraBench.QualifiedAsync();
        bench.Hardware.Fail(CameraCause.ExitFailed);
        int before = bench.Hardware.StillsStarted;

        var first = bench.Driver.ReadSceneLightAsync(CancellationToken.None);
        Assert.That(await CameraBench.OutcomeOfAsync(first), Is.Null);
        Assert.That(await first, Is.EqualTo(SceneLight.Unknown));
        Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(before), "the first look's stills");
        Assert.That(await bench.HealthOfAsync(DevicePart.CameraModule),
            Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));

        var photo = await bench.OutcomeOfAPictureAsync();
        var module = await bench.HealthOfAsync(DevicePart.CameraModule);
        var second = await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(photo, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
            Assert.That(module, Is.EqualTo(
                new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.HardwareFault)));
            Assert.That(second, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
            Assert.That(bench.Hardware.StillsStarted, Is.EqualTo(before + 1), "the photo's still alone");
        });
    }

    /// <summary>
    /// An open camera is lost while nobody waits, and a look is the first to ask after it. It fails for that loss, and
    /// by then the journal holds the loss, once.
    /// </summary>
    [Test]
    public async Task AnOpenCameraLostSinceItsLastPhoto_FailsTheLookThatAsksFirst_AndIsNotedByIt()
    {
        var (bench, feed) = await FeedBench.QualifiedAsync();
        feed.Die();
        await bench.AssertLostAsync();

        var look = await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None));

        // Read before anything else is asked, since a health check would note the loss by itself.
        var noted = bench.Journal.Findings.Count(finding => finding is CameraFinding.CameraLost);
        Assert.Multiple(() =>
        {
            Assert.That(look, CameraBench.FailedAsTheModule(PartReason.HardwareFault));
            Assert.That(noted, Is.EqualTo(1));
            Assert.That((bench.Stills.StillsStarted, bench.Port.Openings), Is.EqualTo((0, 1)));
        });
    }
}
