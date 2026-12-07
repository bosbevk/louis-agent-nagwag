using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Presence;
using static Nagwag.Devices.Contract.Health.DevicePart;

namespace Nagwag.Devices.Service.Tests.Presence;

/// <summary>
/// A presence half counts only when its sensor was trusted before the read and after it, with no change of trust
/// between: ok, and seen by its health check. Each half that doesn't count is named by how its sensor stands after,
/// and by whether its trust changed between the snapshots.
/// </summary>
public class PresenceEvidenceTests
{
    private static readonly PresenceReading Someone = new(new RadarReading(true, 2), new HeatReading(true));

    private HealthRegister _register = null!;
    private PresenceEvidence _evidence = null!;

    /// <summary>The pretend sensors answer both ok, and their first check is done.</summary>
    [SetUp]
    public async Task SetUp()
    {
        HealthRegister.Source[] sensors = [new(new PretendPresenceSensor(), [Radar, HeatSensor])];
        _register = new HealthRegister(DeviceProfile.Camera, sensors, NullLogger<HealthRegister>.Instance);
        await _register.RefreshAsync(CancellationToken.None);
        _evidence = new PresenceEvidence(_register);
    }

    /// <summary>
    /// Trusted before the read and after it, with nothing changed: both halves count, nothing is named.
    /// </summary>
    [Test]
    public void TrustedThroughTheRead_KeepsBothHalves()
    {
        var before = _evidence.TrustNow();

        var reply = _evidence.KeepTrustedHalves(before, Someone);

        Assert.Multiple(() =>
        {
            Assert.That((reply.Radar, reply.Heat), Is.EqualTo((Someone.Radar, Someone.Heat)));
            Assert.That(reply.LeftOut, Is.Empty);
            Assert.That(reply.Unseen, Is.Empty);
            Assert.That(reply.ChangedDuringRead, Is.Empty);
        });
    }

    /// <summary>
    /// Each half is held to its own sensor by its name, not by where it sits in the snapshot: with the snapshot's two
    /// given heat sensor first, the radar unseen before the read still loses the radar's half alone.
    /// </summary>
    [Test]
    public void ASnapshotInAnotherOrder_StillHoldsEachHalfToItsOwnSensor()
    {
        _register.MarkMonitoringFailed(MonitoringKind.HealthCheck, [Radar]);
        var before = _evidence.TrustNow().Reverse().ToList();
        _register.ClearMonitoringFailed(MonitoringKind.HealthCheck, [Radar]);

        var reply = _evidence.KeepTrustedHalves(before, Someone);

        Assert.Multiple(() =>
        {
            Assert.That(reply.Radar, Is.Null);
            Assert.That(reply.Heat, Is.EqualTo(Someone.Heat));
            Assert.That(reply.ChangedDuringRead, Is.EqualTo(new[] { Radar }));
        });
    }

    /// <summary>
    /// The radar unseen before the read and seen again after: its half doesn't count though it is trusted now, and it
    /// is named as changed, not as unseen.
    /// </summary>
    [Test]
    public void UnseenBeforeTheRead_ThenSeenAgain_DoesNotCount()
    {
        _register.MarkMonitoringFailed(MonitoringKind.HealthCheck, [Radar]);
        var before = _evidence.TrustNow();
        _register.ClearMonitoringFailed(MonitoringKind.HealthCheck, [Radar]);

        var reply = _evidence.KeepTrustedHalves(before, Someone);

        Assert.Multiple(() =>
        {
            Assert.That(reply.Radar, Is.Null);
            Assert.That(reply.Heat, Is.EqualTo(Someone.Heat));
            Assert.That(reply.Unseen, Is.Empty);
            Assert.That(reply.ChangedDuringRead, Is.EqualTo(new[] { Radar }));
        });
    }

    /// <summary>
    /// Trusted before and after, but unseen for a while during the read: two snapshots alone would keep it, and the
    /// trust version doesn't.
    /// </summary>
    [Test]
    public void UnseenDuringTheRead_AndSeenAgainBeforeItEnds_DoesNotCount()
    {
        var before = _evidence.TrustNow();
        _register.MarkMonitoringFailed(MonitoringKind.HealthCheck, [Radar]);
        _register.ClearMonitoringFailed(MonitoringKind.HealthCheck, [Radar]);

        var reply = _evidence.KeepTrustedHalves(before, Someone);

        Assert.Multiple(() =>
        {
            Assert.That(reply.Radar, Is.Null);
            Assert.That(reply.Heat, Is.EqualTo(Someone.Heat));
            Assert.That(reply.ChangedDuringRead, Is.EqualTo(new[] { Radar }));
        });
    }

    /// <summary>The radar marked down during the read and ok again by its next check: its half doesn't count.</summary>
    [Test]
    public async Task DownAndOkAgainDuringTheRead_DoesNotCount()
    {
        var before = _evidence.TrustNow();
        _register.MarkDown(Radar, PartReason.NoResponse);
        await _register.RefreshAsync(CancellationToken.None);

        var reply = _evidence.KeepTrustedHalves(before, Someone);

        Assert.Multiple(() =>
        {
            Assert.That(reply.Radar, Is.Null);
            Assert.That(reply.LeftOut, Is.Empty);
            Assert.That(reply.ChangedDuringRead, Is.EqualTo(new[] { Radar }));
        });
    }

    /// <summary>
    /// The radar unseen during the read and still unseen after, while the heat sensor stays trusted: only the radar's
    /// half goes, named both unseen now and changed.
    /// </summary>
    [Test]
    public void TheRadarUntrusted_KeepsTheHeatSensorsHalf()
    {
        var before = _evidence.TrustNow();
        _register.MarkMonitoringFailed(MonitoringKind.HealthCheck, [Radar]);

        var reply = _evidence.KeepTrustedHalves(before, Someone);

        Assert.Multiple(() =>
        {
            Assert.That(reply.Radar, Is.Null);
            Assert.That(reply.Heat, Is.EqualTo(Someone.Heat));
            Assert.That(reply.Unseen.Single().Parts, Is.EqualTo(new[] { Radar }));
            Assert.That(reply.ChangedDuringRead, Is.EqualTo(new[] { Radar }));
        });
    }

    /// <summary>The heat sensor marked down during the read is named in both: down now, and changed.</summary>
    [Test]
    public void DownDuringTheRead_IsNamedDownAndChanged()
    {
        var before = _evidence.TrustNow();
        _register.MarkDown(HeatSensor, PartReason.BadReadings);

        var reply = _evidence.KeepTrustedHalves(before, Someone);

        Assert.Multiple(() =>
        {
            Assert.That(reply.Heat, Is.Null);
            Assert.That(reply.LeftOut.Select(health => health.Part), Is.EqualTo(new[] { HeatSensor }));
            Assert.That(reply.ChangedDuringRead, Is.EqualTo(new[] { HeatSensor }));
        });
    }

    /// <summary>
    /// A sensor down before and after, even with a new reason, didn't change its trust: it is named down, not changed.
    /// </summary>
    [Test]
    public void DownThroughTheRead_IsNotChanged()
    {
        _register.MarkDown(Radar, PartReason.NoResponse);
        var before = _evidence.TrustNow();
        _register.MarkDown(Radar, PartReason.BadReadings);

        var reply = _evidence.KeepTrustedHalves(before, Someone);

        Assert.Multiple(() =>
        {
            Assert.That(reply.Radar, Is.Null);
            Assert.That(reply.LeftOut.Select(health => health.Part), Is.EqualTo(new[] { Radar }));
            Assert.That(reply.ChangedDuringRead, Is.Empty);
        });
    }

    /// <summary>Presence sampling failing during the read is no change of trust: both halves still count.</summary>
    [Test]
    public void AnotherWayOfWatchingFailing_ChangesNoTrust()
    {
        var before = _evidence.TrustNow();
        _register.MarkMonitoringFailed(MonitoringKind.PresenceSampling, [Radar, HeatSensor]);

        var reply = _evidence.KeepTrustedHalves(before, Someone);

        Assert.Multiple(() =>
        {
            Assert.That((reply.Radar, reply.Heat), Is.EqualTo((Someone.Radar, Someone.Heat)));
            Assert.That(reply.ChangedDuringRead, Is.Empty);
        });
    }
}
