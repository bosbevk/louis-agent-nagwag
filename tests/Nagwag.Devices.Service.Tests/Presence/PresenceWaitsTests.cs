using Nagwag.Devices.Contract.Testing.Presence;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Presence;

namespace Nagwag.Devices.Service.Tests.Presence;

/// <summary>
/// The device service waits long enough for any presence sensor that keeps the contract. A shorter wait would mark a
/// good sensor down for being slow.
/// </summary>
public sealed class PresenceWaitsTests
{
    /// <summary>
    /// By default a read and a health check are each given at least as long as the contract lets a sensor take.
    /// </summary>
    [Test]
    public void TheServicesDefaultWaits_AreNoShorterThanThePresenceContracts() =>
        Assert.Multiple(() =>
        {
            Assert.That(new PresenceOptions().ReadDeadline,
                Is.GreaterThanOrEqualTo(PresenceSensorContract.ReadDeadline));
            Assert.That(new HealthOptions().CheckDeadline,
                Is.GreaterThanOrEqualTo(PresenceSensorContract.CheckDeadline));
        });
}
