using System.Text.Json;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Gate.Failures.PartsDown;
using Nagwag.Devices.Service.Tests.State;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using static Nagwag.Devices.Contract.Tools.DeviceTool;

namespace Nagwag.Devices.Service.Tests.Gate.Codes;

/// <summary>
/// The code beside a refusal's words, on the whole service. Only a call the state refused, one that its state's end
/// alone cut off, or one that found the camera busy carries one here, so a program never takes any other failure for
/// one of those.
/// </summary>
public class RefusalCodeTests
{
    private const string Hello = "Hello, this is Nagwag.";

    /// <summary>What stands beside a call the state refused, letter for letter.</summary>
    private const string RefusedByState = """{"code":"state_refused"}""";

    /// <summary>
    /// A picture or a pan cut off by an alert says the state changed, in words and as a code, and a pan so cut off has
    /// reached the camera once.
    /// </summary>
    [TestCase(CameraCaptureFrame, 0)]
    [TestCase(CameraSetPan, 1)]
    public async Task ACameraCallCutOffByItsState_CarriesTheCode(DeviceTool tool, int turns)
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        await using var scenario = new CameraScenario(camera);
        await scenario.StartInDetectionAsync();
        var calling = CallAsync(scenario, tool);
        await (tool == CameraSetPan ? camera.Turning : camera.Capturing).WaitAsync(CameraScenario.Patience);

        scenario.Flow.Send(new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Request));
        var result = await calling;

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo("The camera's state changed while this call ran; ask again."));
            Assert.That(NoteIn(result), Is.EqualTo("""{"code":"state_changed"}"""));
            Assert.That(camera.Asked, Is.EqualTo(turns));
        });
    }

    /// <summary>
    /// A pan whose head went down ended with its state too, but the state isn't what ended it: it failed, and there is
    /// no code.
    /// </summary>
    [Test]
    public async Task ACallWhosePartWentDown_AsItsStateEnded_CarriesNone()
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        await using var scenario = new CameraScenario(camera);
        await scenario.StartInDetectionAsync();
        var detection = scenario.States.Ticket;
        var calling = CallAsync(scenario, CameraSetPan);
        await camera.Turning.WaitAsync(CameraScenario.Patience);

        scenario.Register.MarkDown(DevicePart.HeadPosition, PartReason.HardwareFault);
        var result = await calling;

        Assert.Multiple(() =>
        {
            Assert.That(detection.Lease.IsCancellationRequested, Is.True, "its state ended too");
            Assert.That(TextOf(result), Is.EqualTo(FixedFailure.TextFor(CameraSetPan)));
            Assert.That(NoteIn(result), Is.Null);
        });
    }

    /// <summary>
    /// A call the state doesn't allow says so, in words and as a code, speech too, since none of it was heard. Every
    /// other refusal keeps its words and carries no code, and neither does a call that worked.
    /// </summary>
    [TestCase("camera_capture_frame", "{}", "isn't allowed while the camera is in Watching", false, RefusedByState)]
    [TestCase("thermal_get_hotspots", "{}", "isn't allowed while the camera is in Detection", true, RefusedByState)]
    [TestCase("audio_speak", """{"text":"Hello."}""", "isn't allowed while the camera is in Detection", true,
        RefusedByState)]
    [TestCase("camera_fly", "{}", "isn't a tool of this device", true, null)]
    [TestCase("infrared_set_illumination", """{"output":"ON"}""", "don't match its input schema exactly", true, null)]
    [TestCase("camera_set_pan", """{"degrees":"left"}""", "couldn't be read against its input schema", true, null)]
    [TestCase("camera_set_pan", """{"degrees":400}""", "It did not move.", true, null)]
    [TestCase("motion_get_presence", "{}", "needs a part that isn't ok", true, null)]
    [TestCase("camera_set_pan", """{"degrees":20}""", null, true, null)]
    public async Task OnlyAStateRefusal_CarriesTheCode(string tool, string arguments, string? words, bool isAwake,
        string? note)
    {
        await using var scenario = new CameraScenario();
        await scenario.StartWatchingAsync();
        if (isAwake) await scenario.WalkToDetectionAsync();
        if (tool == MotionGetPresence.Wire()) await LoseThePresenceSensorsAsync(scenario);
        var given = JsonSerializer.Deserialize<Dictionary<string, object?>>(arguments);

        var result = await scenario.Client.CallToolAsync(tool, given).AsTask().WaitAsync(CameraScenario.Patience);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError is true, Is.EqualTo(words is not null));
            Assert.That(TextOf(result), Does.Contain(words ?? ""));
            Assert.That(NoteIn(result), Is.EqualTo(note));
        });
    }

    /// <summary>
    /// A camera that is busy says so in words and as a code, with no seconds, since nobody knows when it is free.
    /// </summary>
    [TestCase(CameraCaptureFrame)]
    [TestCase(CameraSetPan)]
    public async Task ACallWhileTheCameraIsBusy_CarriesThatCode(DeviceTool tool)
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        await using var scenario = new CameraScenario(camera);
        await scenario.StartInDetectionAsync();
        var first = CallAsync(scenario, CameraCaptureFrame);
        await camera.Capturing.WaitAsync(CameraScenario.Patience);

        var result = await CallAsync(scenario, tool);
        camera.LetGo();
        await first;

        Assert.Multiple(() =>
        {
            Assert.That(TextOf(result), Is.EqualTo("The camera is taking a picture. Ask again once it has taken it."));
            Assert.That((RefusalNote.FindIn(result.Meta), RefusalNote.FindSecondsIn(result.Meta)),
                Is.EqualTo(((ToolRefusal?)ToolRefusal.CameraBusy, (int?)null)));
        });
    }

    /// <summary>
    /// Speech cut off by the end of the alert carries no code, whether the speaker stops as told or breaks as it stops,
    /// where the gate answers for it: some of it was heard already, so nobody may say it again.
    /// </summary>
    [TestCase(false, "The speaker was cut off as the camera's state changed, so not all of it was said.")]
    [TestCase(true, "The camera's state changed while this call ran; ask again.")]
    public async Task SpeechCutOffByItsState_CarriesNone(bool breaks, string words)
    {
        var speaker = new StoppedSpeaker(breaks);
        using var logs = new RecordingLogs();
        await using var scenario = CameraScenario.Logged(new PretendCamera(), speaker, logs);
        await scenario.StartWatchingAsync();
        var alert = AlertRequestId.New();
        scenario.Flow.Send(new FlowInput.AlertControl(alert, AlertControlKind.Request));
        await scenario.UntilAsync(OperatingState.Alert);
        var calling = CallAsync(scenario, AudioSpeak);
        await speaker.Speaking.WaitAsync(CameraScenario.Patience);

        scenario.Flow.Send(new FlowInput.AlertControl(alert, AlertControlKind.Clear));
        var result = await calling;

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(words));
            Assert.That(NoteIn(result), Is.Null);
            Assert.That(speaker.TimesAsked, Is.EqualTo(1));
        });
    }

    /// <summary>Marks both presence sensors down, and waits for the Fault that brings.</summary>
    private static async Task LoseThePresenceSensorsAsync(CameraScenario scenario)
    {
        scenario.Register.MarkDown(DevicePart.Radar, PartReason.NoResponse);
        scenario.Register.MarkDown(DevicePart.HeatSensor, PartReason.NoResponse);
        await scenario.UntilAsync(OperatingState.Fault);
    }

    /// <summary>Calls the tool with what it needs; a call that never answers fails the test.</summary>
    private static Task<CallToolResult> CallAsync(CameraScenario scenario, DeviceTool tool)
    {
        var arguments = tool switch
        {
            CameraSetPan => new Dictionary<string, object?> { ["degrees"] = 20 },
            AudioSpeak => new Dictionary<string, object?> { ["text"] = Hello },
            _ => new Dictionary<string, object?>()
        };
        return scenario.Client.CallToolAsync(tool.Wire(), arguments).AsTask().WaitAsync(CameraScenario.Patience);
    }

    /// <summary>The note beside the words of this answer, as it travelled, or none.</summary>
    private static string? NoteIn(CallToolResult result) => result.Meta?["nagwag/refusal"]?.ToJsonString();

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
