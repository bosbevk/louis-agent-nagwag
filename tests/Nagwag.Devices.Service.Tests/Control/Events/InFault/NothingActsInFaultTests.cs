using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera;
using Nagwag.Devices.Service.Tests.Control.Presence;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Storage.Testing;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Events.InFault;

/// <summary>
/// Somebody noticed in Fault is only written down, on the whole camera as it is served: the head isn't turned, the
/// lights stay dark, the speaker says nothing, and a caller may do no more than before. The scene is dark and the
/// lights are their real driver over the pretend hardware, so each part would act if the camera let it.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class NothingActsInFaultTests
{
    /// <summary>How long a test waits, in real time, for a tool's answer.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// How long work a state should never have started is given to light the lights: on the pretend parts it would end
    /// within milliseconds, and nothing says that work never started has ended.
    /// </summary>
    private static readonly TimeSpan TimeToLight = TimeSpan.FromMilliseconds(500);

    /// <summary>How far the pretend head can turn.</summary>
    private static readonly AimReach Reach = new(new AngleRange(-35, 35), new AngleRange(-35, 35));

    /// <summary>The tools that move, sound or light something, each with what a caller would ask.</summary>
    private static readonly (DeviceTool Tool, Dictionary<string, object?> Asked)[] Acting =
    [
        (DeviceTool.CameraSetPan, new Dictionary<string, object?> { ["degrees"] = 20 }),
        (DeviceTool.CameraSetTilt, new Dictionary<string, object?> { ["degrees"] = 10 }),
        (DeviceTool.AudioSpeak, new Dictionary<string, object?> { ["text"] = "Hello, this is Nagwag." }),
        (DeviceTool.InfraredSetIllumination, new Dictionary<string, object?> { ["output"] = "on" })
    ];

    private readonly FakeTimeProvider _clock = new(NineAtNight);
    private readonly CameraWithReach _camera = new(Reach) { Scene = SceneLight.Dark };
    private readonly FailingPresence _presence = new();
    private readonly PretendSpeaker _speaker = new();
    private readonly PretendLightsHardware _lights = new();
    private readonly PretendEventFlow _flow = new();
    private readonly FolderPlatform _platform = new();
    private string _folder = null!;

    /// <summary>A folder with the lights' history installed, so they qualify.</summary>
    [SetUp]
    public async Task InstallTheLightsAsync()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-nothing-acts-").FullName;
        await CameraCompositionTests.InstallAsync(_folder, _platform);
    }

    /// <summary>The folder and its platform go with the test.</summary>
    [TearDown]
    public void RemoveTheLights()
    {
        _platform.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>
    /// The control: in the same dark scene, outside Fault, each part does act. The head turns by itself as the camera
    /// watches, the light comes on by itself as it verifies, and a caller's words are heard in Alert.
    /// </summary>
    [Test]
    public async Task InTheSameScene_OutOfFault_EachPartActs()
    {
        await using var device = await StartWatchingAsync();
        var states = device.Services.GetRequiredService<CameraStates>();

        // Watching: the sweep turns the head in the five seconds the other test passes in Fault.
        for (var reading = 0; reading < 10; reading++)
            await ReadOnceAsync();
        await UntilAsync(() => _camera.AimsAsked.Count > 0, "The sweep's turn");

        // Somebody comes and the board accepts the event, so the camera verifies it, and lights the dark by itself.
        _presence.Sense(Radar(2));
        await ReadOnceAsync();
        var ledger = device.Services.GetRequiredService<EventLedger>();
        await UntilAsync(() => ledger.Driving is not null, "The wake's event");
        _flow.Send(new FlowInput.EventOutcome(ledger.Driving!.Value, Area, OutcomeKind.Accepted));
        await UntilAsync(() => _lights.IsLit, "The light of Verification");

        // In Alert a caller may speak, and the speaker hears it.
        _flow.Send(new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Request));
        await UntilAsync(() => states.Current == Alert, "The camera's Alert");
        var spoken = Acting.Single(acting => acting.Tool == DeviceTool.AudioSpeak);
        await AskAsync(device, spoken.Tool, spoken.Asked);

        Assert.That(_speaker.Said, Is.Not.Empty);
    }

    /// <summary>
    /// Somebody stands before a camera in Fault for five seconds. No part acts by itself, and each tool that would act
    /// is refused for Fault, as it always was there.
    /// </summary>
    [TestCase(DevicePart.CameraModule)]
    [TestCase(DevicePart.Speaker)]
    public async Task AMovementInFault_MovesLightsAndSoundsNothing(DevicePart failed)
    {
        await using var device = await StartWatchingAsync();
        var states = device.Services.GetRequiredService<CameraStates>();
        device.Services.GetRequiredService<HealthRegister>().MarkDown(failed, PartReason.NoResponse);
        await UntilAsync(() => states.Current == Fault, "The camera's Fault");
        var turnsBefore = _camera.AimsAsked.Count;

        _presence.Sense(Radar(2));
        for (var reading = 0; reading < 10; reading++)
            await ReadOnceAsync();
        await SettleAsync(device);
        var answers = new List<string>();
        foreach (var (tool, asked) in Acting)
            answers.Add(await AskAsync(device, tool, asked));

        // Lights' work runs beside the controller, so any started by mistake is given its time before the dark is read.
        await Task.Delay(TimeToLight);

        var refusals = Acting.Select(acting => RefusalOf(acting.Tool));
        Assert.Multiple(() =>
        {
            Assert.That(states.Current, Is.EqualTo(Fault));
            Assert.That(answers, Is.EqualTo(refusals));
            Assert.That(_camera.AimsAsked, Has.Count.EqualTo(turnsBefore), "The head's turns.");
            Assert.That(_lights.IsLit, Is.False, "The light.");
            Assert.That(_lights.IsInhibited, Is.False, "Dark because nobody lit it, not because it is held dark.");
            Assert.That(_speaker.Said, Is.Empty);
            Assert.That(_speaker.Played, Is.Empty);
        });
    }

    /// <summary>The whole camera with every part, the lights too, watching with its lights qualified and ok.</summary>
    private async Task<InMemoryDeviceHost> StartWatchingAsync()
    {
        var device = await InMemoryDeviceHost.StartAsync(builder => builder
                .WithCamera(_camera)
                .WithPresenceSensor(_presence)
                .WithThermalSensor(new PretendThermalSensor())
                .WithSpeaker(_speaker)
                .WithInfraredLights(inputs =>
                    new InfraredLightsDriver(_lights, inputs.History, inputs.Journal, inputs.Time))
                .WithHistoryWriter(_platform.CreateWriter)
                .WithEventFlow(_flow)
                .WithWebHost(web => web.ConfigureServices(services => services.AddSingleton<TimeProvider>(_clock))),
            $"--Lights:HistoryFolder={_folder}");

        var states = device.Services.GetRequiredService<CameraStates>();
        var register = device.Services.GetRequiredService<HealthRegister>();
        var ok = PartHealth.Ok(DevicePart.InfraredLights);
        await UntilAsync(() => states.Current == Watching && register.Parts.Contains(ok), "Watching, the lights ok");
        return device;
    }

    /// <summary>One sample period passes, and the sensors are read in it.</summary>
    private async Task ReadOnceAsync()
    {
        await UntilTimersRanAsync(_clock);
        var read = _presence.Reads.Reached;
        _clock.Advance(TimeSpan.FromMilliseconds(500));
        await UntilAsync(() => _presence.Reads.Reached > read, "The sensors' next reading");
    }

    /// <summary>
    /// Waits until the controller has taken what the sensors said: it reads a clear the board sends after it, for a
    /// request nobody made, and that request is closed then.
    /// </summary>
    private async Task SettleAsync(InMemoryDeviceHost device)
    {
        var request = AlertRequestId.New();
        _flow.Send(new FlowInput.AlertControl(request, AlertControlKind.Clear));

        var closed = device.Services.GetRequiredService<ClosedRequests>();
        await UntilAsync(() => closed.IsClosed(request), "The board's clear");
    }

    /// <summary>Asks for this tool over MCP, as the brain would, and answers its words.</summary>
    private static async Task<string> AskAsync(
        InMemoryDeviceHost device, DeviceTool tool, Dictionary<string, object?> asked)
    {
        var answer = await device.Client.CallToolAsync(tool.Wire(), asked).AsTask().WaitAsync(Patience);
        return string.Concat(answer.Content.OfType<TextContentBlock>().Select(block => block.Text));
    }

    /// <summary>What the gate answers a caller of this tool in Fault.</summary>
    private static string RefusalOf(DeviceTool tool)
    {
        var refused = new StateRefusedHoles(tool.Wire(), Fault);
        return MessageText.Format(GateToolMessage.StateRefused, refused);
    }
}
