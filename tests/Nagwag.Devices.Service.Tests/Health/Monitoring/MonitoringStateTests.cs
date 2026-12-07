using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Service.Health.Monitoring;

namespace Nagwag.Devices.Service.Tests.Health.Monitoring;

/// <summary>
/// What each way of watching can't see, and each driver's newest check: a check stops being the newest once its
/// driver is asked again, each driver's checks stand apart, and the faults it hands out are a copy, in order.
/// </summary>
public class MonitoringStateTests
{
    /// <summary>
    /// A driver's check is its newest until the driver is asked again, and another driver's check changes nothing of
    /// it.
    /// </summary>
    [Test]
    public void ACheck_IsTheNewest_UntilItsOwnDriverIsAskedAgain()
    {
        var monitoring = new MonitoringState();

        monitoring.CheckStarted(0, 1);
        monitoring.CheckStarted(1, 2);
        var firstAfterAnother = monitoring.IsNewestCheck(0, 1);
        monitoring.CheckStarted(0, 3);

        Assert.Multiple(() =>
        {
            Assert.That(firstAfterAnother, Is.True);
            Assert.That(monitoring.IsNewestCheck(0, 1), Is.False);
            Assert.That(monitoring.IsNewestCheck(0, 3), Is.True);
            Assert.That(monitoring.IsNewestCheck(1, 2), Is.True);
            Assert.That(monitoring.IsNewestCheck(2, 0), Is.True, "A driver never asked has no check to be newer.");
        });
    }

    /// <summary>
    /// Marking says whether it changed what is seen, the faults come in kind order with their parts in the
    /// inventory's, and a list handed out doesn't change when the parts are seen again.
    /// </summary>
    [Test]
    public void Faults_AreACopy_InOrder_AndAMarkSaysWhetherItChangedAny()
    {
        var monitoring = new MonitoringState();

        var first = monitoring.Mark(MonitoringKind.HealthCheck, [DevicePart.Speaker, DevicePart.CameraModule], false);
        var again = monitoring.Mark(MonitoringKind.HealthCheck, [DevicePart.Speaker], false);
        var faults = monitoring.Faults();
        var seen = monitoring.Mark(MonitoringKind.HealthCheck, [DevicePart.Speaker, DevicePart.CameraModule], true);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.True);
            Assert.That(again, Is.False);
            Assert.That(seen, Is.True);
            Assert.That(faults.Single().Monitor, Is.EqualTo(MonitoringKind.HealthCheck));
            Assert.That(faults.Single().Parts, Is.EqualTo(new[] { DevicePart.CameraModule, DevicePart.Speaker }));
            Assert.That(monitoring.Faults(), Is.Empty);
        });
    }
}
