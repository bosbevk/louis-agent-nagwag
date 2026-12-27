using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Health.Noticed;
using Nagwag.Devices.Service.Tests.State;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Contract.Tools.DeviceTool;

namespace Nagwag.Devices.Service.Tests.Health.Trust;

/// <summary>
/// On the whole service, a camera whose module is only degraded, as one that slows down for its warmth, still takes a
/// picture, judges the light and wakes for somebody. One that stopped is refused, and no other part gains by it.
/// </summary>
public sealed class SlowedCameraTests
{
    /// <summary>The camera's module works, but its warmth holds it back.</summary>
    private static readonly PartHealth Slowed =
        new(DevicePart.CameraModule, PartCondition.Degraded, PartReason.Overheated);

    private PretendCamera _camera = null!;
    private CameraScenario _scenario = null!;

    /// <summary>A complete camera around the pretend parts, not yet started.</summary>
    [SetUp]
    public void SetUp()
    {
        _camera = new PretendCamera { Scene = SceneLight.Dark };
        _scenario = new CameraScenario(_camera);
    }

    /// <summary>Stops the camera and lets its parts go.</summary>
    [TearDown]
    public async Task TearDown() => await _scenario.DisposeAsync();

    /// <summary>
    /// An ordinary photo comes from a slowed camera, whose health stays as it said, and the Eye still works.
    /// </summary>
    [Test]
    public async Task ASlowedCamera_TakesAnOrdinaryPhoto_AndStaysAsItWas()
    {
        await _scenario.StartInDetectionAsync();
        await SayAsync(Slowed);

        var photo = await CallAsync(CameraCaptureFrame);

        // Fault follows the readiness, which changes at once, so it says there will be none without a wait.
        Assert.Multiple(() =>
        {
            Assert.That(photo.IsError, Is.Not.True, WordsOf(photo));
            Assert.That(photo.Content.OfType<ResourceLinkBlock>().Count(), Is.EqualTo(1));
            Assert.That(HealthOf(DevicePart.CameraModule), Is.EqualTo(Slowed));
            Assert.That(_scenario.Register.Readiness, Is.EqualTo(Readiness.Ready));
            Assert.That(_scenario.States.Current, Is.EqualTo(Detection));
        });
    }

    /// <summary>
    /// The Eye's own look at the light, asked while it verifies, is answered by a slowed camera, so a dark scene
    /// still brings its light on.
    /// </summary>
    [Test]
    public async Task ASlowedCamera_AnswersALookAtTheLight()
    {
        _camera.Answer(Slowed);
        await using var rig = await ControllerRig.WithLightsAsync(_camera);
        await rig.StartWatchingAsync();

        await rig.VerifyAsync();
        await ControllerRig.UntilAsync(
            () => rig.Lights!.Hardware.IsLit || rig.Register.Readiness == Readiness.Lost, "The look's end");

        Assert.Multiple(() =>
        {
            Assert.That(_camera.SceneReads, Is.EqualTo(1));
            Assert.That(rig.Lights!.Hardware.IsLit, Is.True);
            Assert.That(rig.Register.Parts.Single(health => health.Part == DevicePart.CameraModule),
                Is.EqualTo(Slowed));
        });
    }

    /// <summary>A required camera that is only degraded leaves the Eye ready and meets the need for one.</summary>
    [Test]
    public async Task ASlowedCamera_LeavesTheEyeReady_AndMeetsItsNeed()
    {
        await _scenario.StartWatchingAsync();
        await SayAsync(Slowed);

        var check = _scenario.Register.Check(new CapabilityRule([DevicePart.CameraModule]));

        Assert.Multiple(() =>
        {
            Assert.That(_scenario.Register.Readiness, Is.EqualTo(Readiness.Ready));
            Assert.That(check.IsMet, Is.True);
            Assert.That(check.Failing, Is.Empty);
        });
    }

    /// <summary>
    /// Somebody who moves in front of a watching Eye opens an event on the first reading that sees them, slowed camera
    /// or not, and the event drives the Eye on to a look at them once the board accepts it.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task SomebodyMoving_OpensAnEventThatDrives_AsSoonAsWhenAllIsWell(bool slowed)
    {
        await _scenario.StartWatchingAsync();
        await SayAsync(slowed ? Slowed : PartHealth.Ok(DevicePart.CameraModule));
        await using var page = new HealthPage(_scenario.Client);

        await _scenario.WalkToDetectionAsync();
        var newest = await page.UntilAnotherAsync(before: null);
        Assert.That(newest, Is.EqualTo(
            new PageEvent(newest?.EventId, "2026-12-07T21:00:00.5Z", "radar", IsDriving: true)));

        var visit = JsonSerializer.Deserialize<DeviceEventId>($"\"{newest!.EventId}\"");
        _scenario.Flow.Send(new FlowInput.EventOutcome(visit, ControllerRig.Area, OutcomeKind.Accepted));
        await _scenario.UntilAsync(Verification);
        Assert.That(_scenario.Register.Readiness, Is.EqualTo(Readiness.Ready));
    }

    /// <summary>A camera too hot to work is lost, and its photo is refused at the gate, naming it and why.</summary>
    [Test]
    public async Task AStoppedCamera_IsLost_AndRefusedAtTheGate_WithItsReason()
    {
        await _scenario.StartWatchingAsync();
        await SayAsync(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.Overheated));
        await _scenario.UntilAsync(Fault);

        var photo = await CallAsync(CameraCaptureFrame);

        Assert.Multiple(() =>
        {
            Assert.That(_scenario.Register.Readiness, Is.EqualTo(Readiness.Lost));
            Assert.That(WordsOf(photo), Is.EqualTo(
                RefusalOf(CameraCaptureFrame, new PartNotOkHoles("camera_module", "unavailable", "overheated"))));
        });
    }

    /// <summary>
    /// With the radar gone, a motion sensor that is only degraded doesn't stand in for it: the Eye is lost, and who is
    /// there can't be asked.
    /// </summary>
    [Test]
    public async Task ADegradedMotionSensor_WithTheRadarGone_LosesTheEye()
    {
        await _scenario.StartWatchingAsync();
        _scenario.Presence.Answer(new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse));
        await SayAsync(new PartHealth(DevicePart.HeatSensor, PartCondition.Degraded, PartReason.BadReadings));
        await _scenario.UntilAsync(Fault);

        var presence = await CallAsync(MotionGetPresence);

        Assert.Multiple(() =>
        {
            Assert.That(_scenario.Register.Readiness, Is.EqualTo(Readiness.Lost));
            Assert.That(WordsOf(presence), Is.EqualTo(RefusalOf(MotionGetPresence,
                new PartNotOkHoles("radar", "unavailable", "no_response"),
                new PartNotOkHoles("heat_sensor", "degraded", "bad_readings"))));
        });
    }

    /// <summary>
    /// With the radar and the camera both degraded and the motion sensor ok, the Eye is ready and lists both with why,
    /// and what the radar reads still doesn't count.
    /// </summary>
    [Test]
    public async Task ADegradedRadar_BesideASlowedCamera_IsStillNotBelieved()
    {
        var radar = new PartHealth(DevicePart.Radar, PartCondition.Degraded, PartReason.BadReadings);
        await _scenario.StartWatchingAsync();
        _scenario.Presence.Sense(new PresenceReading(new RadarReading(true, 2), new HeatReading(true)));
        _camera.Answer(Slowed);
        await SayAsync(radar);

        var presence = await CallAsync(MotionGetPresence);

        Assert.That(presence.IsError, Is.Not.True, WordsOf(presence));
        var reading = presence.StructuredContent!.Value;
        Assert.Multiple(() =>
        {
            Assert.That(_scenario.Register.Readiness, Is.EqualTo(Readiness.Ready));
            Assert.That(_scenario.Register.Parts.Where(health => health.Condition == PartCondition.Degraded),
                Is.EqualTo(new[] { Slowed, radar }));
            Assert.That(reading.GetProperty("radar").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(reading.GetProperty("heat").ValueKind, Is.EqualTo(JsonValueKind.Object));
        });
    }

    /// <summary>Makes this part's pretend driver answer this, and has the service ask every driver at once.</summary>
    private async Task SayAsync(PartHealth health)
    {
        if (health.Part == DevicePart.CameraModule)
            _camera.Answer(health);
        else
            _scenario.Presence.Answer(health);

        await _scenario.Register.RefreshAsync(CancellationToken.None);
    }

    /// <summary>Calls a tool that takes nothing, through the whole service.</summary>
    private Task<CallToolResult> CallAsync(DeviceTool tool) =>
        _scenario.Client.CallToolAsync(tool.Wire()).AsTask().WaitAsync(CameraScenario.Patience);

    /// <summary>One part's health as the service's register holds it now.</summary>
    private PartHealth HealthOf(DevicePart part) => _scenario.Register.Parts.Single(health => health.Part == part);

    /// <summary>What the gate says when it refuses this tool for these parts.</summary>
    private static string RefusalOf(DeviceTool tool, params PartNotOkHoles[] parts)
    {
        var why = string.Join("; ", parts.Select(part => MessageText.Format(GateToolMessage.PartNotOk, part)));
        var refused = new PartsNotOkHoles(tool.Wire(), why);
        return MessageText.Format(GateToolMessage.PartsNotOk, refused);
    }

    /// <summary>The words an answer holds.</summary>
    private static string WordsOf(CallToolResult result) =>
        string.Join(' ', result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
