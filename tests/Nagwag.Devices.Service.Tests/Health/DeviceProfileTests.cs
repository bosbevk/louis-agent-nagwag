using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;

namespace Nagwag.Devices.Service.Tests.Health;

/// <summary>
/// The camera's profile says, for every part of its hardware, whether it is required, optional or not yet monitored,
/// sees presence in the radar or the heat sensor, and names the first thing a set of parts doesn't give.
/// </summary>
public class DeviceProfileTests
{
    /// <summary>Every part the camera was given, the way a complete camera is built.</summary>
    private static readonly HashSet<DevicePart> Complete =
    [
        DevicePart.CameraModule, DevicePart.FrameStore, DevicePart.HeadPosition, DevicePart.Radar,
        DevicePart.HeatSensor, DevicePart.ThermalSensor, DevicePart.Speaker
    ];

    /// <summary>The camera, the frame store, the head's position and the speaker are required.</summary>
    [TestCase(DevicePart.CameraModule)]
    [TestCase(DevicePart.FrameStore)]
    [TestCase(DevicePart.HeadPosition)]
    [TestCase(DevicePart.Speaker)]
    public void TheCamera_RequiresIt(DevicePart part) =>
        Assert.That(DeviceProfile.Camera.PolicyOf(part), Is.EqualTo(PartPolicy.Required));

    /// <summary>
    /// The radar, the heat sensor, the thermal sensor and the infrared lights are optional, each on its own, so the
    /// lights' failure never takes the camera down.
    /// </summary>
    [TestCase(DevicePart.Radar)]
    [TestCase(DevicePart.HeatSensor)]
    [TestCase(DevicePart.ThermalSensor)]
    [TestCase(DevicePart.InfraredLights)]
    public void TheCamera_TakesItAsOptional(DevicePart part) =>
        Assert.That(DeviceProfile.Camera.PolicyOf(part), Is.EqualTo(PartPolicy.Optional));

    /// <summary>A part no driver answers for yet is named, and not monitored.</summary>
    [TestCase(DevicePart.ServoSupply)]
    [TestCase(DevicePart.CoreSupply)]
    [TestCase(DevicePart.Sonar)]
    [TestCase(DevicePart.Microphones)]
    [TestCase(DevicePart.BoardLink)]
    public void TheCamera_DoesNotMonitorIt(DevicePart part) =>
        Assert.That(DeviceProfile.Camera.PolicyOf(part), Is.EqualTo(PartPolicy.NotMonitored));

    /// <summary>
    /// The camera without motors differs from the moving one in its head alone, which is optional there, so its
    /// camera answers for the module by itself.
    /// </summary>
    [Test]
    public void TheFixedCamera_DiffersInItsHeadAlone()
    {
        var differing = Enum.GetValues<DevicePart>()
            .Where(part => DeviceProfile.FixedCamera.PolicyOf(part) != DeviceProfile.Camera.PolicyOf(part));

        Assert.Multiple(() =>
        {
            Assert.That(differing, Is.EqualTo(new[] { DevicePart.HeadPosition }));
            Assert.That(DeviceProfile.FixedCamera.PolicyOf(DevicePart.HeadPosition), Is.EqualTo(PartPolicy.Optional));
            Assert.That(DeviceProfile.FixedCamera.Capabilities.Single().AnyOf,
                Is.EqualTo(DeviceProfile.Camera.Capabilities.Single().AnyOf));
            Assert.That((DeviceProfile.Camera.Turns, DeviceProfile.FixedCamera.Turns), Is.EqualTo((true, false)));
            Assert.That(DeviceProfile.Camera.CameraParts,
                Is.EqualTo(new[] { DevicePart.CameraModule, DevicePart.HeadPosition }));
            Assert.That(DeviceProfile.FixedCamera.CameraParts, Is.EqualTo(new[] { DevicePart.CameraModule }));
        });
    }

    /// <summary>Presence is the camera's one capability: the radar or the heat sensor.</summary>
    [Test]
    public void TheCamerasPresence_IsTheRadarOrTheHeatSensor()
    {
        var capabilities = DeviceProfile.Camera.Capabilities;

        Assert.That(capabilities, Has.Count.EqualTo(1));
        Assert.That(capabilities[0].AnyOf, Is.EqualTo(new[] { DevicePart.Radar, DevicePart.HeatSensor }));
    }

    /// <summary>
    /// A profile that leaves a part of the hardware without a policy is refused, naming the policies.
    /// </summary>
    [Test]
    public void AProfileLeavingOutAPart_IsRefused()
    {
        var allButOne = Enum.GetValues<DevicePart>()
            .Where(part => part != DevicePart.Microphones)
            .ToDictionary(part => part, _ => PartPolicy.NotMonitored);

        var refusal = Assert.Throws<ArgumentException>(() => _ = new DeviceProfile(allButOne, []));

        Assert.That(refusal.ParamName, Is.EqualTo("policies"));
    }

    /// <summary>
    /// A complete camera misses nothing, though no part without a driver was given; one with only the heat sensor for
    /// presence misses nothing either.
    /// </summary>
    [Test]
    public void ACompleteCamera_MissesNothing()
    {
        var heatOnly = Complete.Where(part => part != DevicePart.Radar).ToHashSet();

        Assert.That(DeviceProfile.Camera.TryFindMissing(Complete, out _), Is.False);
        Assert.That(DeviceProfile.Camera.TryFindMissing(heatOnly, out _), Is.False);
    }

    /// <summary>A camera with no speaker is missing it, named by the name it travels by.</summary>
    [Test]
    public void ACameraWithNoSpeaker_IsMissingIt()
    {
        var noSpeaker = Complete.Where(part => part != DevicePart.Speaker).ToHashSet();
        var speaker = new RequiredPartMissingHoles("speaker");

        Assert.That(DeviceProfile.Camera.TryFindMissing(noSpeaker, out var refusal), Is.True);
        Assert.That(refusal, Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.RequiredPartMissing, speaker)));
    }

    /// <summary>A camera with neither presence part is missing presence, named by both its parts.</summary>
    [Test]
    public void ACameraWithNoPresence_IsMissingTheRadarOrTheHeatSensor()
    {
        var noPresence = Complete.Except([DevicePart.Radar, DevicePart.HeatSensor]).ToHashSet();
        var presence = new RequiredCapabilityMissingHoles("radar or heat_sensor");

        Assert.That(DeviceProfile.Camera.TryFindMissing(noPresence, out var refusal), Is.True);
        Assert.That(refusal,
            Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.RequiredCapabilityMissing, presence)));
    }
}
