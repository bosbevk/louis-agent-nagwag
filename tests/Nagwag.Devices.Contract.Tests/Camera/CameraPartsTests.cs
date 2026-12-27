using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Tests.Camera;

/// <summary>
/// A camera with motors answers for two parts, the camera module and the head's position, and one without for its
/// module alone. Each list is said once on the contract that the service, the pretend camera and a real driver share.
/// </summary>
public class CameraPartsTests
{
    /// <summary>The parts are the camera module and the head's position, in that order.</summary>
    [Test]
    public void ACamera_AnswersForItsModuleAndItsHeadsPosition() =>
        Assert.That(ICamera.Parts, Is.EqualTo(new[] { DevicePart.CameraModule, DevicePart.HeadPosition }));

    /// <summary>Without motors there is no head to answer for, so the camera module is all there is.</summary>
    [Test]
    public void ACameraWithoutMotors_AnswersForItsModuleAlone() =>
        Assert.That(ICamera.FixedParts, Is.EqualTo(new[] { DevicePart.CameraModule }));

    /// <summary>No one who reads either list of parts can change it for everyone else.</summary>
    [TestCaseSource(nameof(BothLists))]
    public void TheParts_CannotBeChangedByWhoeverReadsThem(IReadOnlyList<DevicePart> parts) =>
        Assert.That(parts, Is.Not.InstanceOf<DevicePart[]>().And.Not.InstanceOf<List<DevicePart>>());

    /// <summary>The parts of a camera with motors, and of one without.</summary>
    private static IEnumerable<TestCaseData> BothLists() =>
    [
        new TestCaseData<IReadOnlyList<DevicePart>>(ICamera.Parts).SetArgDisplayNames("WithMotors"),
        new TestCaseData<IReadOnlyList<DevicePart>>(ICamera.FixedParts).SetArgDisplayNames("WithoutMotors")
    ];
}
