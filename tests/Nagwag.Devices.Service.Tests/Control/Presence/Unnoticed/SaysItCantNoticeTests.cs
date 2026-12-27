using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control.Events;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;
using static Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed.UncountedDrive;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed;

/// <summary>
/// An Eye whose presence sensors can't get anybody written down doesn't say it is ready: on the whole service, on its
/// health page and to .NET's health checks.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class SaysItCantNoticeTests : IAsyncDisposable
{
    /// <summary>What a device that can note nobody says, though nothing it needs is lost.</summary>
    private static readonly (Readiness, HealthStatus) Waits = (Readiness.Waiting, HealthStatus.Degraded);

    /// <summary>What a device that can do its job says.</summary>
    private static readonly (Readiness, HealthStatus) IsReady = (Readiness.Ready, HealthStatus.Healthy);

    private readonly UncountedDrive _eye = new();

    /// <summary>Stops the service.</summary>
    [TearDown]
    public async ValueTask DisposeAsync() => await _eye.DisposeAsync();

    /// <summary>
    /// While the sensors' check fails, somebody who walks past isn't written down and the device says it waits. Once
    /// the check answers again it says ready, and the next one is written down.
    /// </summary>
    [Test]
    public async Task SensorsItsCheckCantSee_NobodyIsWrittenDown_AndTheEyeSaysItWaits()
    {
        await _eye.StartAsync();

        _eye.Scenario.Presence.FailChecksWith(new IOException("The sensors' bus stopped answering."));
        await _eye.CheckAsync();
        await _eye.WalkPastAsync();
        var unseen = await _eye.SaidAsync();
        var noted = (await _eye.PageAsync()).NewestEvent;

        _eye.Scenario.Presence.StopFailingChecks();
        await _eye.CheckAsync();
        var seen = await _eye.SaidAsync();
        await _eye.WalkPastAsync();
        var next = (await _eye.PageAsync()).NewestEvent;

        Assert.Multiple(() =>
        {
            Assert.That(unseen, Is.EqualTo(Waits));
            Assert.That(noted, Is.Null);
            Assert.That(seen, Is.EqualTo(IsReady));
            Assert.That(next, Is.Not.Null);
        });
    }

    /// <summary>
    /// While every sample fails, somebody who walks past isn't written down and the device says it waits. With the
    /// first reading that comes through it says ready, and the next one is written down.
    /// </summary>
    [Test]
    public async Task SamplingThatKeepsFailing_NobodyIsWrittenDown_AndTheEyeSaysItWaits()
    {
        await _eye.StartAsync();

        _eye.Scenario.Presence.FailWith(new IOException("The sensors' link is lost."));
        await _eye.WalkPastAsync();
        var failing = await _eye.SaidAsync();
        var page = await _eye.PageAsync();

        _eye.Scenario.Presence.StopFailing();
        await _eye.ReadForAsync(Nobody(), TimeSpan.FromSeconds(1));
        await _eye.SettleAsync();
        var read = await _eye.SaidAsync();
        await _eye.WalkPastAsync();
        var next = (await _eye.PageAsync()).NewestEvent;

        Assert.Multiple(() =>
        {
            Assert.That(failing, Is.EqualTo(Waits));
            Assert.That(page.Monitoring.Select(fault => fault.Monitor),
                Is.EqualTo(new[] { MonitoringKind.PresenceSampling }));
            Assert.That(page.NewestEvent, Is.Null);
            Assert.That(read, Is.EqualTo(IsReady));
            Assert.That(next, Is.Not.Null);
        });
    }

    /// <summary>
    /// A check that answers with one sensor's fault marks that one down and leaves the other unseen, so nobody is
    /// written down and the device says it waits.
    /// </summary>
    [TestCase(DevicePart.Radar)]
    [TestCase(DevicePart.HeatSensor)]
    public async Task ACheckThatFaultsOneSensor_LeavesTheOtherUnseen_AndTheEyeSaysItWaits(DevicePart faulted)
    {
        await _eye.StartAsync();

        _eye.Scenario.Presence.FailChecksWith(new PartFailedException(faulted, PartReason.NoResponse));
        await _eye.CheckAsync();
        await _eye.WalkPastAsync();
        var said = await _eye.SaidAsync();
        var page = await _eye.PageAsync();

        Assert.Multiple(() =>
        {
            Assert.That(said, Is.EqualTo(Waits));
            Assert.That(page.State, Is.EqualTo(Watching));
            Assert.That(page.NewestEvent, Is.Null);
        });
    }

    /// <summary>
    /// A read that faults one sensor takes the other's half with it. Every read doing so, the device says it waits,
    /// though a good health check has the faulted sensor ok again, and nobody is written down.
    /// </summary>
    [TestCase(DevicePart.Radar)]
    [TestCase(DevicePart.HeatSensor)]
    public async Task EveryReadThatFaultsOneSensor_NobodyIsWrittenDown_AndTheEyeSaysItWaits(DevicePart faulted)
    {
        await _eye.StartAsync();

        _eye.Scenario.Presence.FailWith(new PartFailedException(faulted, PartReason.NoResponse));
        await _eye.ReadForAsync(Nobody(), TimeSpan.FromSeconds(2));
        await _eye.CheckAsync();
        var checkedOk = _eye.Scenario.Register.Parts.Single(health => health.Part == faulted);
        var afterTheCheck = await _eye.SaidAsync();
        await _eye.WalkPastAsync();
        var afterTheWalk = await _eye.SaidAsync();
        var page = await _eye.PageAsync();

        Assert.Multiple(() =>
        {
            Assert.That(checkedOk, Is.EqualTo(PartHealth.Ok(faulted)));
            Assert.That(afterTheCheck, Is.EqualTo(Waits));
            Assert.That(afterTheWalk, Is.EqualTo(Waits));
            Assert.That(page.NewestEvent, Is.Null);
        });
    }

    /// <summary>
    /// A visit under way when both sensors go unseen stays as it is, its event still driving, before the board has
    /// answered it and after, while the device says it waits.
    /// </summary>
    [TestCase(Detection)]
    [TestCase(Verification)]
    public async Task AVisitUnderWay_GoesOn_WhileTheEyeSaysItWaits(OperatingState visit)
    {
        await _eye.StartAsync();
        await _eye.ReadForAsync(Moving(), TimeSpan.FromSeconds(2));
        await _eye.Scenario.UntilAsync(Detection);
        var ledger = _eye.Scenario.Server.Services.GetRequiredService<EventLedger>();
        await UntilAsync(() => ledger.Driving is not null, "The visit's event");
        var id = ledger.Driving!.Value;
        if (visit == Verification)
            _eye.Scenario.Flow.Send(new FlowInput.EventOutcome(id, Area, OutcomeKind.Accepted));
        await _eye.Scenario.UntilAsync(visit);

        _eye.Scenario.Presence.FailChecksWith(new IOException("The sensors' bus stopped answering."));
        await _eye.CheckAsync();
        await _eye.ReadForAsync(Nobody(), TimeSpan.FromSeconds(2));
        await _eye.WalkPastAsync();
        var said = await _eye.SaidAsync();
        var page = await _eye.PageAsync();

        Assert.Multiple(() =>
        {
            Assert.That(said, Is.EqualTo(Waits));
            Assert.That(page.State, Is.EqualTo(visit));
            Assert.That(page.NewestEvent?.EventId, Is.EqualTo(id));
            Assert.That(page.NewestEvent?.IsDriving, Is.True);
        });
    }

    /// <summary>
    /// In Fault for a lost speaker, with the sensors unseen, the camera still watches again once the speaker is back,
    /// and then says it waits.
    /// </summary>
    [Test]
    public async Task InFaultForTheSpeaker_WithTheSensorsUnseen_TheCameraWatchesAgain_SayingItWaits()
    {
        await _eye.StartAsync();
        var lost = new PartHealth(DevicePart.Speaker, PartCondition.Unavailable, PartReason.NoResponse);
        _eye.Scenario.Speaker.Answer(lost);
        await _eye.CheckAsync();
        await _eye.Scenario.UntilAsync(Fault);
        _eye.Scenario.Presence.FailChecksWith(new IOException("The sensors' bus stopped answering."));
        await _eye.CheckAsync();

        _eye.Scenario.Speaker.Answer(PartHealth.Ok(DevicePart.Speaker));
        await _eye.CheckAsync();

        await _eye.Scenario.UntilAsync(Watching);
        Assert.That(await _eye.SaidAsync(), Is.EqualTo(Waits));
    }
}
