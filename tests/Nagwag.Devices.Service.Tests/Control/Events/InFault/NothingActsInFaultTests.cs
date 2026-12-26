using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Events;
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
using Nagwag.Devices.Service.Tests.Hosting.Qualification;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Events.InFault;

/// <summary>
/// Somebody noticed in Fault is only written down, on the whole camera as it is served: the head isn't turned, the
/// lights and the speaker hear nothing, and a caller may do no more than before.
/// </summary>
public sealed class NothingActsInFaultTests
{
    /// <summary>How long a test waits, in real time, for a tool's answer.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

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
    private readonly CameraWithReach _camera = new(Reach);
    private readonly FailingPresence _presence = new();
    private readonly PretendSpeaker _speaker = new();
    private readonly HeldLights _lights = new(held: false);
    private readonly PretendEventFlow _flow = new();

    /// <summary>
    /// Somebody stands before a camera in Fault for five seconds. No part that acts was asked anything, and each tool
    /// that would act is refused for Fault, as it always was there.
    /// </summary>
    [Test]
    public async Task AMovementInFault_MovesLightsAndSoundsNothing()
    {
        await using var device = await StartInFaultAsync();
        var turnsBefore = _camera.AimsAsked.Count;
        var lightsBefore = _lights.Asked;

        _presence.Sense(Radar(2));
        for (var reading = 0; reading < 10; reading++)
            await ReadOnceAsync();
        await SettleAsync(device);
        var answers = new List<string>();
        foreach (var (tool, asked) in Acting)
            answers.Add(await AskAsync(device, tool, asked));

        var refusals = Acting.Select(acting => RefusalOf(acting.Tool));
        Assert.Multiple(() =>
        {
            Assert.That(device.Services.GetRequiredService<CameraStates>().Current, Is.EqualTo(Fault));
            Assert.That(answers, Is.EqualTo(refusals));
            Assert.That(_camera.AimsAsked, Has.Count.EqualTo(turnsBefore));
            Assert.That(_lights.Asked, Is.EqualTo(lightsBefore));
            Assert.That(_speaker.Said, Is.Empty);
            Assert.That(_speaker.Played, Is.Empty);
        });
    }

    /// <summary>The whole camera with every part, the lights too, whose camera module has just failed.</summary>
    private async Task<InMemoryDeviceHost> StartInFaultAsync()
    {
        var device = await InMemoryDeviceHost.StartAsync(builder => builder
            .WithCamera(_camera)
            .WithPresenceSensor(_presence)
            .WithThermalSensor(new PretendThermalSensor())
            .WithSpeaker(_speaker)
            .WithInfraredLights(_ => _lights)
            .WithEventFlow(_flow)
            .WithWebHost(web => web.ConfigureServices(services => services.AddSingleton<TimeProvider>(_clock))));

        var states = device.Services.GetRequiredService<CameraStates>();
        await UntilAsync(() => states.Current == Watching, "The camera's watch");
        device.Services.GetRequiredService<HealthRegister>()
            .MarkDown(DevicePart.CameraModule, PartReason.NoResponse);
        await UntilAsync(() => states.Current == Fault, "The camera's Fault");
        return device;
    }

    /// <summary>One sample period passes, and the sensors are read in it.</summary>
    private async Task ReadOnceAsync()
    {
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
