using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Health.Trust;

namespace Nagwag.Devices.Service.Tests.Health.Trust;

/// <summary>
/// An ok part does its job, whichever it is. A degraded one doesn't, but for the camera's module, and a part that is
/// gone, missing or not watched never does.
/// </summary>
public sealed class PartDutyTests
{
    /// <summary>
    /// Of every part the device can have, each degraded in turn, the camera's module alone still does its job, so a
    /// part nobody thought of is refused.
    /// </summary>
    [Test]
    public void OfEveryPartDegraded_OnlyTheCamerasModuleDoesItsJob()
    {
        var working = Enum.GetValues<DevicePart>()
            .Where(part => PartDuty.DoesItsJob(new PartHealth(part, PartCondition.Degraded, PartReason.Overheated)));

        Assert.That(working, Is.EqualTo(new[] { DevicePart.CameraModule }));
    }

    /// <summary>Every part that is ok does its job.</summary>
    [Test]
    public void EveryPartThatIsOk_DoesItsJob() =>
        Assert.That(Enum.GetValues<DevicePart>().Select(PartHealth.Ok).All(PartDuty.DoesItsJob), Is.True);

    /// <summary>A part that is gone, missing or not watched doesn't do its job, the camera's module included.</summary>
    [TestCase(PartCondition.Unavailable, PartReason.Overheated)]
    [TestCase(PartCondition.NotFitted, PartReason.NotFitted)]
    [TestCase(PartCondition.NotMonitored, PartReason.NoDriver)]
    public void APartThatIsNotThere_NeverDoesItsJob(PartCondition condition, PartReason reason)
    {
        var parts = Enum.GetValues<DevicePart>().Select(part => new PartHealth(part, condition, reason));

        Assert.That(parts.Where(PartDuty.DoesItsJob), Is.Empty);
    }
}
