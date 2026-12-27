using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Presence.Wiring;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Gate.Failures.PartsDown;
using Nagwag.Devices.Service.Tests.Gate.Fakes;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.Hosting.Composition;
using Nagwag.Devices.Service.Tests.Hosting.Fitting;
using Nagwag.Devices.Service.Tests.State;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using static Nagwag.Devices.Contract.Tools.DeviceTool;

namespace Nagwag.Devices.Service.Tests.Gate.Actions;

/// <summary>
/// The bench's picture switch on the whole service, asked over MCP while the camera watches: it lets a picture in and
/// nothing else, only beside the pretend event flow, and only as its setting stood when the service was built. The
/// camera keeps watching meanwhile, and a picture there fails and is cut off as in any other state.
/// </summary>
public class PicturesInWatchingTests
{
    /// <summary>The switch's own key.</summary>
    private const string Key = "Bench:PicturesInWatching";

    /// <summary>The argument that turns the switch on.</summary>
    private const string SwitchOn = $"--{Key}=True";

    private static readonly TimeSpan Patience = CameraScenario.Patience;

    /// <summary>
    /// With the switch off a picture is refused for its state, and with it on the same call answers one.
    /// </summary>
    [Test]
    public async Task InWatching_APhotoIsRefusedWithTheSwitchOff_AndTakenWithItOn()
    {
        await using var off = new CameraScenario();
        await using var on = new CameraScenario(new PretendCamera(), SwitchOn);
        await off.StartWatchingAsync();
        await on.StartWatchingAsync();

        var refused = await CallAsync(off.Client, CameraCaptureFrame);
        var taken = await CallAsync(on.Client, CameraCaptureFrame);

        Assert.Multiple(() =>
        {
            AssertRefusedInWatching(refused, CameraCaptureFrame);
            Assert.That(taken.IsError, Is.Not.True, TextOf(taken));
            Assert.That(taken.Content.OfType<ResourceLinkBlock>().Count(), Is.EqualTo(1));
            Assert.That(on.States.Current, Is.EqualTo(OperatingState.Watching));
        });
    }

    /// <summary>A pan, a tilt, speech and the lights' on stay refused in Watching, the switch off or on.</summary>
    [Test]
    public async Task TurnTiltSpeechAndLight_StayRefused_BothWays([Values("False", "True")] string word)
    {
        await using var scenario = new CameraScenario(new PretendCamera(), $"--{Key}={word}");
        await scenario.StartWatchingAsync();

        foreach (var tool in (DeviceTool[])[CameraSetPan, CameraSetTilt, AudioSpeak, InfraredSetIllumination])
            AssertRefusedInWatching(await CallAsync(scenario.Client, tool), tool);

        Assert.Multiple(() =>
        {
            Assert.That(scenario.Camera.Aim, Is.EqualTo(AimAngles.Home));
            Assert.That(scenario.Speaker.Said, Is.Empty);
        });
    }

    /// <summary>
    /// Beside a flow that isn't the pretend one the setting opens nothing, while the same device on the pretend flow
    /// takes the picture.
    /// </summary>
    [Test]
    public async Task BesideARealEventFlow_ItIsOff()
    {
        var besideAnother = await CaptureInWatchingAsync(new OpenFlow());
        var besideThePretend = await CaptureInWatchingAsync(new PretendEventFlow());

        Assert.Multiple(() =>
        {
            AssertRefusedInWatching(besideAnother, CameraCaptureFrame);
            Assert.That(besideThePretend.IsError, Is.Not.True, TextOf(besideThePretend));
        });
    }

    /// <summary>
    /// The real camera has no motors, so the switch holds on it as it does on the pretend one.
    /// </summary>
    [Test]
    public async Task OnTheRealCamera_WhichHasNoMotors_ItIsOn()
    {
        // Built and never started, over pretend camera hardware, so nothing reaches for a board's camera.
        var args = CompleteCamera.Arguments(["--Composition:Camera=Real", "--Composition:Head=None", SwitchOn]);
        var builder = CameraComposition.Compose(args, new PretendEventFlow())
            .WithCameraHardware(() => new PretendCameraHardware());
        await using var service = CompositionTests.Built(builder, out _);

        var permissions = service.Services.GetRequiredService<CallPermissions>();

        Assert.That(permissions.Allows(OperatingState.Watching, DeviceAction.CameraCaptureFrame), Is.True);
    }

    /// <summary>The setting changed while the service runs changes nothing, turned on or turned off.</summary>
    [TestCase("False", "True")]
    [TestCase("True", "False")]
    public async Task ItIsReadOnce_AtTheStart(string atTheStart, string later)
    {
        await using var scenario = new CameraScenario(new PretendCamera(), $"--{Key}={atTheStart}");
        await scenario.StartWatchingAsync();

        scenario.Settings[Key] = later;
        var result = await CallAsync(scenario.Client, CameraCaptureFrame);

        Assert.Multiple(() =>
        {
            Assert.That(scenario.Settings[Key], Is.EqualTo(later));
            Assert.That(result.IsError == true, Is.EqualTo(atTheStart == "False"), TextOf(result));
        });
    }

    /// <summary>
    /// A real motion sensor's sighting wakes the camera while a caller's picture runs: the picture is stopped, its
    /// caller is told to ask again, and nothing is kept.
    /// </summary>
    [Test]
    public async Task ARealPresence_StillWakesIt_WhileAPhotoRuns()
    {
        var lines = new PretendSensorLines();
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        // The clock is the real one, so the watch's sweep rests an hour: a turn, held too, would keep the photo out.
        var builder = CompositionTests
            .RealPresence(lines, new PretendRadarPort(), SwitchOn, "--Controller:SweepDwell=01:00:00")
            .WithCamera(camera);
        await using var service = CompositionTests.Built(builder, out var server);
        var states = service.Services.GetRequiredService<CameraStates>();
        var stopped = false;
        CallToolResult? answer = null;

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await using var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Watching, "The camera's watch");
            // Called with no timeout of its own, since the test waits its patience for the stop before it lets go.
            var photo = client.CallToolAsync(CameraCaptureFrame.Wire()).AsTask();
            await ControllerRig.UntilAsync(() => camera.CapturesAsked > 0, "The picture's start");

            lines.Line(new PresenceWiringOptions().HeatSensorPin).Set(true);
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Detection, "The camera's detection");
            stopped = await Task.WhenAny(camera.Cancelled, Task.Delay(Patience)) == camera.Cancelled;
            camera.LetGo();
            answer = await photo.WaitAsync(Patience);
        });

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(stopped, Is.True, "The camera woke, and the picture went on.");
            Assert.That(answer?.IsError, Is.True);
            Assert.That(TextOf(answer!), Is.EqualTo(MessageText.Template(GateToolMessage.StateChangedDuringCall)));
            Assert.That(service.Services.GetRequiredService<FrameStore>().Count, Is.Zero);
        });
    }

    /// <summary>
    /// Somebody sensed wakes the camera too while its watch's own turn waits behind a caller's picture: the picture is
    /// stopped, and the turn, whose state is over, never reaches the head.
    /// </summary>
    [Test]
    public async Task APresence_StillWakesIt_WhileTheSweepWaitsBehindAPhoto()
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        await using var scenario = new CameraScenario(camera, SwitchOn);
        await scenario.StartWatchingAsync();
        // The sweep looks where the head is as it starts, and again once its rest is over and it is about to turn.
        await ControllerRig.UntilAsync(() => camera.AimReads == 1, "The sweep's start");

        var photo = scenario.Client.CallToolAsync(CameraCaptureFrame.Wire()).AsTask();
        await ControllerRig.UntilAsync(() => camera.CapturesAsked > 0, "The picture's start");
        await scenario.PassTimeAsync(new ControllerOptions().SweepDwell + TimeSpan.FromSeconds(1));
        await ControllerRig.UntilAsync(() => camera.AimReads == 2, "The end of the sweep's rest");
        await scenario.WalkToDetectionAsync();
        var stopped = await Task.WhenAny(camera.Cancelled, Task.Delay(Patience)) == camera.Cancelled;
        camera.LetGo();
        var answer = await photo.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(stopped, Is.True, "The camera woke, and the picture went on.");
            Assert.That(TextOf(answer), Is.EqualTo(MessageText.Template(GateToolMessage.StateChangedDuringCall)));
            Assert.That(scenario.States.Current, Is.EqualTo(OperatingState.Detection));
            Assert.That(camera.Asked, Is.Zero);
        });
    }

    /// <summary>
    /// A picture that fails while the camera watches is answered as failed, and its module down takes the camera to
    /// Fault, as in any other state.
    /// </summary>
    [Test]
    public async Task APhotoThatFails_TakesTheCameraToFault()
    {
        var camera = new PretendCamera();
        await using var scenario = new CameraScenario(camera, SwitchOn);
        await scenario.StartWatchingAsync();

        camera.Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.HardwareFault));
        var failed = await CallAsync(scenario.Client, CameraCaptureFrame);
        await scenario.UntilAsync(OperatingState.Fault);

        Assert.Multiple(() =>
        {
            Assert.That(failed.IsError, Is.True);
            Assert.That(TextOf(failed), Is.EqualTo(FixedFailure.TextFor(CameraCaptureFrame)));
            Assert.That(scenario.CameraModule, Is.EqualTo(PartCondition.Unavailable));
        });
    }

    /// <summary>
    /// Once the module that failed a picture answers its check again, the camera watches again by itself, and somebody
    /// sensed wakes it as before.
    /// </summary>
    [Test]
    public async Task AfterAPhotoThatFailed_ItWatchesAgain_AndAPresenceWakesIt()
    {
        var camera = new PretendCamera();
        await using var scenario = new CameraScenario(camera, SwitchOn);
        await scenario.StartWatchingAsync();
        camera.Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.HardwareFault));
        var failed = await CallAsync(scenario.Client, CameraCaptureFrame);
        await scenario.UntilAsync(OperatingState.Fault);

        camera.Answer(PartHealth.Ok(DevicePart.CameraModule));
        await scenario.PassTimeAsync(new HealthOptions().RefreshPeriod + TimeSpan.FromSeconds(1));
        await scenario.UntilAsync(OperatingState.Watching);
        await scenario.WalkToDetectionAsync();

        Assert.Multiple(() =>
        {
            Assert.That(failed.IsError, Is.True);
            Assert.That(scenario.CameraModule, Is.EqualTo(PartCondition.Ok));
            Assert.That(scenario.States.Current, Is.EqualTo(OperatingState.Detection));
        });
    }

    /// <summary>
    /// Asks a camera of pretend parts on this flow, with the switch turned on, for a picture once it watches.
    /// </summary>
    private static async Task<CallToolResult> CaptureInWatchingAsync(IEventFlow flow)
    {
        var builder = CompleteCamera.Create(new PretendCamera(), new PretendPresenceSensor(),
            new PretendThermalSensor(), new PretendSpeaker(), flow, SwitchOn);
        await using var service = CompositionTests.Built(builder, out var server);
        await service.StartAsync().WaitAsync(Patience);
        await using var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);
        var states = service.Services.GetRequiredService<CameraStates>();
        await ControllerRig.UntilAsync(() => states.Current == OperatingState.Watching, "The camera's watch");

        return await CallAsync(client, CameraCaptureFrame);
    }

    /// <summary>
    /// Calls the tool as the brain would, with what it needs; a call that never answers fails the test.
    /// </summary>
    private static async Task<CallToolResult> CallAsync(McpClient client, DeviceTool tool)
    {
        var arguments = tool switch
        {
            CameraSetPan or CameraSetTilt => new Dictionary<string, object?> { ["degrees"] = 20 },
            AudioSpeak => new Dictionary<string, object?> { ["text"] = "Hello, this is Nagwag." },
            InfraredSetIllumination => new Dictionary<string, object?> { ["output"] = "on" },
            _ => new Dictionary<string, object?>()
        };
        return await client.CallToolAsync(tool.Wire(), arguments).AsTask().WaitAsync(Patience);
    }

    /// <summary>The call was refused by the gate for the state alone, naming the tool and Watching.</summary>
    private static void AssertRefusedInWatching(CallToolResult result, DeviceTool tool)
    {
        var refused = new StateRefusedHoles(tool.Wire(), OperatingState.Watching);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Format(GateToolMessage.StateRefused, refused)));
        });
    }

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
