using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;

namespace Nagwag.Devices.Emulators.Tests.Health;

/// <summary>
/// A pretend camera whose module is only degraded still takes its picture and judges the light. A pretend head,
/// speaker or thermal sensor that is only degraded refuses, as one that is gone does.
/// </summary>
public sealed class DegradedPartTests
{
    /// <summary>A degraded camera takes its picture, and its health stays as it was set.</summary>
    [Test]
    public async Task ADegradedCamera_TakesItsPicture()
    {
        var slowed = Degraded(DevicePart.CameraModule);
        var camera = new PretendCamera();
        camera.Answer(slowed);

        Assert.That(async () => await camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None),
            Throws.Nothing);
        Assert.That(camera.Requests, Has.Count.EqualTo(1));
        Assert.That(await camera.CheckHealthAsync(CancellationToken.None), Does.Contain(slowed));
    }

    /// <summary>A degraded camera judges the scene's light, as a test set it.</summary>
    [Test]
    public void ADegradedCamera_JudgesTheLight()
    {
        var camera = new PretendCamera { Scene = SceneLight.Dark };
        camera.Answer(Degraded(DevicePart.CameraModule));

        var light = SceneLight.Unknown;
        Assert.That(async () => light = await camera.ReadSceneLightAsync(CancellationToken.None), Throws.Nothing);
        Assert.That(light, Is.EqualTo(SceneLight.Dark));
    }

    /// <summary>A degraded head doesn't turn.</summary>
    [Test]
    public void ADegradedHead_RefusesToTurn()
    {
        var camera = new PretendCamera();
        camera.Answer(Degraded(DevicePart.HeadPosition));

        AssertRefuses(DevicePart.HeadPosition, () => camera.AimAtAsync(new AimAngles(10, 0), CancellationToken.None));
        Assert.That(camera.Aim, Is.EqualTo(AimAngles.Home));
    }

    /// <summary>A degraded speaker says nothing.</summary>
    [Test]
    public void ADegradedSpeaker_RefusesToSpeak()
    {
        var speaker = new PretendSpeaker();
        speaker.Answer(Degraded(DevicePart.Speaker));

        AssertRefuses(DevicePart.Speaker, () => speaker.SpeakAsync("Hello.", 60, CancellationToken.None));
        Assert.That(speaker.Said, Is.Empty);
    }

    /// <summary>A degraded thermal sensor finds nothing.</summary>
    [Test]
    public void ADegradedThermalSensor_RefusesToSearch()
    {
        var sensor = new PretendThermalSensor();
        sensor.Answer(Degraded(DevicePart.ThermalSensor));

        AssertRefuses(DevicePart.ThermalSensor, () => sensor.FindHotspotsAsync(CancellationToken.None));
    }

    /// <summary>This part works, but its warmth holds it back.</summary>
    private static PartHealth Degraded(DevicePart part) => new(part, PartCondition.Degraded, PartReason.Overheated);

    /// <summary>The call fails as a real driver's would, naming this part and why.</summary>
    private static void AssertRefuses(DevicePart part, AsyncTestDelegate call)
    {
        var failure = Assert.CatchAsync<PartFailedException>(call);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Part, Is.EqualTo(part));
            Assert.That(failure?.Reason, Is.EqualTo(PartReason.Overheated));
        });
    }
}
