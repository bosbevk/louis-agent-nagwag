using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Emulators.Tests.Camera;

/// <summary>
/// The pretend camera judges the scene's light as a test says, can't judge until it is told, counts each read it
/// answers, and still reads with only its head failed.
/// </summary>
public class PretendCameraSceneTests
{
    /// <summary>A camera that was never told how lit the scene is can't judge it, and doesn't throw.</summary>
    [Test]
    public async Task ANewCamera_CantJudgeTheScene()
    {
        var light = await new PretendCamera().ReadSceneLightAsync(CancellationToken.None);

        Assert.That(light, Is.EqualTo(SceneLight.Unknown));
    }

    /// <summary>Each light a test sets is the light the next read answers.</summary>
    [TestCase(SceneLight.Dark)]
    [TestCase(SceneLight.Light)]
    [TestCase(SceneLight.Unknown)]
    public async Task ASceneSet_IsWhatAReadAnswers(SceneLight set)
    {
        var camera = new PretendCamera { Scene = set };

        var light = await camera.ReadSceneLightAsync(CancellationToken.None);

        Assert.That(light, Is.EqualTo(set));
    }

    /// <summary>A scene set after a first read is what the next read answers.</summary>
    [Test]
    public async Task ASceneSetBetweenReads_ChangesTheNextAnswer()
    {
        var camera = new PretendCamera { Scene = SceneLight.Dark };
        var first = await camera.ReadSceneLightAsync(CancellationToken.None);

        camera.Scene = SceneLight.Light;
        var second = await camera.ReadSceneLightAsync(CancellationToken.None);

        Assert.That((first, second), Is.EqualTo((SceneLight.Dark, SceneLight.Light)));
    }

    /// <summary>The camera counts each read it answers, none before the first.</summary>
    [Test]
    public async Task EachRead_IsCounted()
    {
        var camera = new PretendCamera();
        var before = camera.SceneReads;

        await camera.ReadSceneLightAsync(CancellationToken.None);
        await camera.ReadSceneLightAsync(CancellationToken.None);

        Assert.That((before, camera.SceneReads), Is.EqualTo((0, 2)));
    }

    /// <summary>A camera whose head alone has failed still judges the scene: a read needs only its module.</summary>
    [Test]
    public async Task WithOnlyItsHeadFailed_AReadStillAnswers()
    {
        var stuck = new PretendCamera { Scene = SceneLight.Dark };
        stuck.Answer(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault));

        var light = await stuck.ReadSceneLightAsync(CancellationToken.None);

        Assert.That(light, Is.EqualTo(SceneLight.Dark));
    }

    /// <summary>A read whose caller has already given up isn't counted.</summary>
    [Test]
    public void AReadAlreadyCancelled_IsNotCounted()
    {
        var camera = new PretendCamera();

        // The pretend camera answers a caller that gave up with a cancelled task, never by throwing as it is called.
        _ = camera.ReadSceneLightAsync(new CancellationToken(canceled: true));

        Assert.That(camera.SceneReads, Is.Zero);
    }
}
