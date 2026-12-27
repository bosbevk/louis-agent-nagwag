using System.Diagnostics;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;

namespace Nagwag.Devices.Service.Tests.Hosting.Fitting;

/// <summary>
/// When a device counts as having a real motor: when any driver in the drivers' project answers for its head, which the
/// real camera never does.
/// </summary>
public class FittedMotorTests
{
    /// <summary>
    /// Each driver with the parts it answers for, and whether that is a real motor. The presence driver given the head
    /// stands in for a driver of the head nobody has named.
    /// </summary>
    private static IEnumerable<TestCaseData> Drivers()
    {
        yield return Row(typeof(HeadDriver), [DevicePart.HeadPosition, DevicePart.ServoSupply], true);
        yield return Row(typeof(PresenceSensorDriver), [DevicePart.HeadPosition], true);
        yield return Row(typeof(CameraDriver), ICamera.FixedParts, false);
        yield return Row(typeof(PretendCamera), ICamera.Parts, false);
        yield return Row(typeof(PresenceSensorDriver), IPresenceSensor.Parts, false);
    }

    /// <summary>A real driver that answers for the head has a motor, and every other row here has none.</summary>
    [TestCaseSource(nameof(Drivers))]
    public void ARealDriverOfTheHead_HasAMotor(Type driver, IReadOnlyList<DevicePart> parts, bool hasAMotor) =>
        Assert.That(FittedParts.TurnsAHead(driver, parts), Is.EqualTo(hasAMotor));

    /// <summary>A device with the real camera and the real presence sensors has no real motor.</summary>
    [Test]
    public void TheRealCameraAndSensors_HaveNoMotor()
    {
        var parts = new FittedParts(DeviceProfile.FixedCamera);

        // Only the drivers' types are asked here, so neither is ever made.
        parts.FitCamera<CameraDriver>(_ => throw new UnreachableException());
        parts.FitPresenceSensor<PresenceSensorDriver>(_ => throw new UnreachableException());

        Assert.Multiple(() =>
        {
            Assert.That(parts.Parts, Is.SupersetOf(ICamera.FixedParts.Concat(IPresenceSensor.Parts)));
            Assert.That(parts.Parts, Does.Not.Contain(DevicePart.HeadPosition));
            Assert.That(parts.HasARealMotor, Is.False);
        });
    }

    /// <summary>One row, named for its driver and its parts.</summary>
    private static TestCaseData Row(Type driver, IReadOnlyList<DevicePart> parts, bool hasAMotor) =>
        new TestCaseData(driver, parts, hasAMotor)
            .SetArgDisplayNames(driver.Name, string.Join(" and ", parts), $"{hasAMotor}");
}
