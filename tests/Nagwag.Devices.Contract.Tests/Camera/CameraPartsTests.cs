using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Tests.Camera;

/// <summary>
/// A camera answers for two parts, the camera module and the head's position, said once on the contract that the
/// service, the pretend camera and a real driver all share.
/// </summary>
public class CameraPartsTests
{
    /// <summary>The parts are the camera module and the head's position, in that order.</summary>
    [Test]
    public void ACamera_AnswersForItsModuleAndItsHeadsPosition() =>
        Assert.That(ICamera.Parts, Is.EqualTo(new[] { DevicePart.CameraModule, DevicePart.HeadPosition }));

    /// <summary>No one who reads the parts can change them for everyone else.</summary>
    [Test]
    public void TheParts_CannotBeChangedByWhoeverReadsThem() =>
        Assert.That(ICamera.Parts, Is.Not.InstanceOf<DevicePart[]>().And.Not.InstanceOf<List<DevicePart>>());
}
