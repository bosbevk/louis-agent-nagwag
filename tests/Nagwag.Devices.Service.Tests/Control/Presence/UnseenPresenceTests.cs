using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence;

/// <summary>
/// A presence sensor its health check can't see is no evidence either way: while the radar and the heat sensor go
/// unseen, or while their trust changes during a read, their readings of nobody never end a visit, and once the
/// check sees them again, they count again.
/// </summary>
public class UnseenPresenceTests
{
    private ControllerRig _rig = null!;

    /// <summary>A test's own controller, fresh each time.</summary>
    [SetUp]
    public void SetUp() => _rig = new ControllerRig();

    /// <summary>Stops the controller and lets its parts go.</summary>
    [TearDown]
    public async Task TearDown() => await _rig.DisposeAsync();

    /// <summary>
    /// Someone sensed, then the sensors' health check fails while they read nobody: the visit never ends, though their
    /// last health is ok and the window has passed twice over.
    /// </summary>
    [Test]
    public async Task SensorsItsCheckCantSee_NeverEndAVisit()
    {
        await _rig.StartWatchingAsync();
        await _rig.SenseUntilAsync(Radar(4), Detection);

        _rig.Presence.FailChecksWith(new IOException("the sensors' bus stopped answering"));
        await _rig.Register.RefreshAsync(CancellationToken.None);
        _rig.Presence.Sense(Nobody());
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(20));

        Assert.That(_rig.States.Current, Is.EqualTo(Detection));
    }

    /// <summary>
    /// Someone sensed, then the sensors read nobody while each read sees their health check fail and answer again: no
    /// sample counts, so the visit never ends, though both are trusted before and after every read.
    /// </summary>
    [Test]
    public async Task SensorsWhoseTrustChangesDuringEachRead_NeverEndAVisit()
    {
        await _rig.StartWatchingAsync();
        await _rig.SenseUntilAsync(Radar(4), Detection);

        DevicePart[] both = [DevicePart.Radar, DevicePart.HeatSensor];
        _rig.Presence.DuringRead(() =>
        {
            _rig.Register.MarkMonitoringFailed(MonitoringKind.HealthCheck, both);
            _rig.Register.ClearMonitoringFailed(MonitoringKind.HealthCheck, both);
        });
        _rig.Presence.Sense(Nobody());
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(20));

        Assert.That(_rig.States.Current, Is.EqualTo(Detection));
    }

    /// <summary>
    /// Once the check sees the sensors again, their nobody counts again, and the visit ends a whole window later.
    /// </summary>
    [Test]
    public async Task SensorsSeenAgain_CountAgain()
    {
        await _rig.StartWatchingAsync();
        await _rig.SenseUntilAsync(Radar(4), Detection);
        _rig.Presence.FailChecksWith(new IOException("the sensors' bus stopped answering"));
        await _rig.Register.RefreshAsync(CancellationToken.None);
        _rig.Presence.Sense(Nobody());
        await _rig.PassTimeAsync(TimeSpan.FromSeconds(15));

        _rig.Presence.StopFailingChecks();
        await _rig.Register.RefreshAsync(CancellationToken.None);
        var gone = await _rig.PassTimeUntilAsync(Recovery, TimeSpan.FromSeconds(20));

        Assert.That(gone, Is.InRange(TimeSpan.FromSeconds(9.5), TimeSpan.FromSeconds(11)));
    }
}
