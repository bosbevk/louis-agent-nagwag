using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Tests.State;
using Nagwag.Devices.Service.Tests.Tools.Fakes;

namespace Nagwag.Devices.Service.Tests.Tools;

/// <summary>
/// A part the register holds ok fails while a tool's call is under way: the gate lets the call in, the driver reports
/// its hardware fault, and the part is marked down at once, so the next call is refused at the gate.
/// </summary>
public class DriverFaultTests
{
    private CameraScenario _scenario = null!;

    /// <summary>A complete camera around the pretend parts, not yet started.</summary>
    [SetUp]
    public void SetUp() => _scenario = new CameraScenario();

    /// <summary>Its service stops with it.</summary>
    [TearDown]
    public async Task TearDown() => await _scenario.DisposeAsync();

    /// <summary>
    /// The camera's module fails during a picture: the picture fails, the module is marked down with the driver's
    /// reason, the camera goes to Fault, and the next picture is refused naming the module.
    /// </summary>
    [Test]
    public async Task AModuleThatFailsDuringAPicture_IsMarkedDown_AndTheNextPictureIsRefused()
    {
        await _scenario.StartInDetectionAsync();
        var camera = (PretendCamera)_scenario.Camera;
        camera.Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse));
        var part = new PartNotOkHoles("camera_module", "unavailable", "no_response");
        var refused = new PartsNotOkHoles(CaptureFrame, MessageText.Format(GateToolMessage.PartNotOk, part));

        var failed = await CallAsync(CaptureFrame);
        await _scenario.UntilAsync(OperatingState.Fault);
        var next = await CallAsync(CaptureFrame);

        Assert.Multiple(() =>
        {
            Assert.That(failed.IsError, Is.True);
            Assert.That(HealthOf(DevicePart.CameraModule),
                Is.EqualTo(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse)));
            Assert.That(TextOf(next), Is.EqualTo(MessageText.Format(GateToolMessage.PartsNotOk, refused)));
        });
    }

    /// <summary>
    /// A picture the caller cancels while the camera takes it marks nothing down: the module stays ok and the camera
    /// stays in Detection.
    /// </summary>
    [Test]
    public async Task APictureCancelledByItsCaller_MarksNothingDown()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(12, 0));
        await using var scenario = new CameraScenario(camera);
        await scenario.StartInDetectionAsync();
        using var cancel = new CancellationTokenSource();
        var capture = scenario.Client.CallToolAsync(CaptureFrame, cancellationToken: cancel.Token).AsTask();
        await camera.Capturing.WaitAsync(CameraScenario.Patience);

        await cancel.CancelAsync();
        Assert.That(async () => await capture, Throws.InstanceOf<OperationCanceledException>());
        await camera.Cancelled.WaitAsync(CameraScenario.Patience);

        Assert.Multiple(() =>
        {
            Assert.That(scenario.CameraModule, Is.EqualTo(PartCondition.Ok));
            Assert.That(scenario.States.Current, Is.EqualTo(OperatingState.Detection));
        });
    }

    /// <summary>
    /// The thermal sensor fails during a search: the search fails, the sensor is marked down with the driver's reason,
    /// the camera keeps watching, since it can work without it, and the next search is refused naming the sensor.
    /// </summary>
    [Test]
    public async Task AThermalSensorThatFailsDuringASearch_IsMarkedDown_AndTheNextSearchIsRefused()
    {
        await _scenario.StartWatchingAsync();
        _scenario.Thermal.Answer(new PartHealth(DevicePart.ThermalSensor, PartCondition.Unavailable,
            PartReason.NoResponse));
        var part = new PartNotOkHoles("thermal_sensor", "unavailable", "no_response");
        var refused = new PartsNotOkHoles(FindHotspots, MessageText.Format(GateToolMessage.PartNotOk, part));

        var failed = await CallAsync(FindHotspots);
        var next = await CallAsync(FindHotspots);

        Assert.Multiple(() =>
        {
            Assert.That(failed.IsError, Is.True);
            Assert.That(HealthOf(DevicePart.ThermalSensor),
                Is.EqualTo(new PartHealth(DevicePart.ThermalSensor, PartCondition.Unavailable, PartReason.NoResponse)));
            Assert.That(_scenario.States.Current, Is.EqualTo(OperatingState.Watching));
            Assert.That(TextOf(next), Is.EqualTo(MessageText.Format(GateToolMessage.PartsNotOk, refused)));
        });
    }

    /// <summary>
    /// The speaker fails during an utterance in Alert: nothing is said, the speaker is marked down with the driver's
    /// reason, the camera goes to Fault, and the next utterance is refused there.
    /// </summary>
    [Test]
    public async Task ASpeakerThatFailsDuringAnUtterance_IsMarkedDown_AndTheNextIsRefused()
    {
        await _scenario.StartInAlertAsync();
        _scenario.Speaker.Answer(new PartHealth(DevicePart.Speaker, PartCondition.Unavailable, PartReason.Overheated));
        var stateRefused = new StateRefusedHoles(Speak, OperatingState.Fault);

        var failed = await SpeakAsync();
        await _scenario.UntilAsync(OperatingState.Fault);
        var next = await SpeakAsync();

        Assert.Multiple(() =>
        {
            Assert.That(failed.IsError, Is.True);
            Assert.That(_scenario.Speaker.Said, Is.Empty);
            Assert.That(HealthOf(DevicePart.Speaker),
                Is.EqualTo(new PartHealth(DevicePart.Speaker, PartCondition.Unavailable, PartReason.Overheated)));
            Assert.That(TextOf(next), Is.EqualTo(MessageText.Format(GateToolMessage.StateRefused, stateRefused)));
        });
    }

    private static string CaptureFrame => DeviceTool.CameraCaptureFrame.Wire();

    private static string FindHotspots => DeviceTool.ThermalGetHotspots.Wire();

    private static string Speak => DeviceTool.AudioSpeak.Wire();

    /// <summary>Calls a tool that takes nothing, through the whole service.</summary>
    private Task<CallToolResult> CallAsync(string tool) =>
        _scenario.Client.CallToolAsync(tool).AsTask().WaitAsync(CameraScenario.Patience);

    /// <summary>Asks the speaker to say a short line, through the whole service.</summary>
    private Task<CallToolResult> SpeakAsync() =>
        _scenario.Client.CallToolAsync(Speak, new Dictionary<string, object?> { ["text"] = "Please leave." }).AsTask()
            .WaitAsync(CameraScenario.Patience);

    /// <summary>One part's health as the service's register holds it now.</summary>
    private PartHealth HealthOf(DevicePart part) => _scenario.Register.Parts.Single(health => health.Part == part);

    /// <summary>The one line of text an answer holds.</summary>
    private static string TextOf(CallToolResult result) =>
        result.Content.OfType<TextContentBlock>().Single().Text;
}
