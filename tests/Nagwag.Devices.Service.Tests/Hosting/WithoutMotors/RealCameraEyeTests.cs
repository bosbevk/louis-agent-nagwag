using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Presence;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Hosting.Composition;
using Nagwag.Devices.Service.Tests.Hosting.Fitting;

namespace Nagwag.Devices.Service.Tests.Hosting.WithoutMotors;

/// <summary>
/// The Eye on the real camera's driver, over pretend camera hardware, out of Fault: it wakes on either sensor, a
/// caller's picture gives way to waking, and its own look at the light takes no still.
/// </summary>
[NonParallelizable]
public sealed class RealCameraEyeTests
{
    /// <summary>How long a call may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private PretendCameraHardware _hardware = null!;
    private FailingPresence _presence = null!;
    private PretendEventFlow _flow = null!;

    /// <summary>Fresh pretend parts for each test, with nobody sensed.</summary>
    [SetUp]
    public void SetUp()
    {
        _hardware = new PretendCameraHardware();
        _presence = new FailingPresence();
        _flow = new PretendEventFlow();
    }

    /// <summary>With either sensor broken it still watches, and the other alone wakes it.</summary>
    [TestCase(DevicePart.Radar)]
    [TestCase(DevicePart.HeatSensor)]
    public async Task OneSensorGone_ItWatches_AndTheOtherWakesIt(DevicePart broken)
    {
        _presence.Answer(FixedEye.Down(broken));
        await using var service = CompositionTests.Built(Composed(), out _);

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await ReachedAsync(service, OperatingState.Watching);
            _presence.Sense(FixedEye.Somebody());
            await ReachedAsync(service, OperatingState.Detection);
        });

        Assert.That(thrown, Is.Null);
    }

    /// <summary>
    /// Somebody sensed cuts off a picture taken while it watched: the caller is told to ask again, nothing is kept and
    /// the camera isn't at fault, so the next picture works.
    /// </summary>
    [Test]
    public async Task APictureCutOffByWaking_IsToldToAskAgain_AndTheNextOneWorks()
    {
        await using var service = CompositionTests.Built(Composed("--Bench:PicturesInWatching=True"), out var server);
        CallToolResult? cutOff = null;
        CallToolResult? next = null;
        int keptOfTheFirst = -1;

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await ReachedAsync(service, OperatingState.Watching);
            await using var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);
            var held = _hardware.Hold();
            var first = CaptureAsync(client);
            await held.Reached.WaitAsync(Patience);

            _presence.Sense(FixedEye.Somebody());
            await ReachedAsync(service, OperatingState.Detection);
            cutOff = await first;
            keptOfTheFirst = service.Services.GetRequiredService<FrameStore>().Count;
            next = await CaptureAsync(client);
        });

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(TextOf(cutOff),
                Is.EqualTo("The camera's state changed while this call ran; ask again."));
            Assert.That(keptOfTheFirst, Is.Zero, "pictures kept of the one cut off");
            Assert.That(next?.IsError, Is.Not.True, TextOf(next));
            Assert.That(next?.Content.OfType<ResourceLinkBlock>().Count(), Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Once the board accepts the event, an Eye whose lights work looks at how light it is. The driver can't tell, and
    /// takes no still to say so, and the Eye goes on verifying with its module ok.
    /// </summary>
    [Test]
    public async Task AnAcceptedEvent_IsVerified_WithOneLookAtTheLight()
    {
        // The composition's own lights are locked out with no history to read, and then nobody looks.
        using var logs = new RecordingLogs();
        var builder = Composed().WithInfraredLights(_ => new DarkLights()).WithWebHost(web =>
            web.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(logs)));
        await using var service = CompositionTests.Built(builder, out _);
        var ledger = service.Services.GetRequiredService<EventLedger>();
        var couldNotTell = MessageText.Template(ControllerMessage.SceneUnknown);
        PartHealth? module = null;

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await ReachedAsync(service, OperatingState.Watching);
            _presence.Sense(FixedEye.Somebody());

            // The state changes first, and the event opens a moment later.
            await ReachedAsync(service, OperatingState.Detection);
            await ControllerRig.UntilAsync(() => ledger.Driving.HasValue, "The event");
            var visit = ledger.Driving!.Value;
            _flow.Send(new FlowInput.EventOutcome(visit, "front-yard", OutcomeKind.Accepted));
            await ReachedAsync(service, OperatingState.Verification);
            await ControllerRig.UntilAsync(() => logs.Entries.Any(entry => entry.Text == couldNotTell),
                "The look at the light");

            var register = service.Services.GetRequiredService<HealthRegister>();
            await register.RefreshAsync(CancellationToken.None);
            module = register.Parts.Single(health => health.Part == DevicePart.CameraModule);
            Assert.That(StateOf(service), Is.EqualTo(OperatingState.Verification));
        });

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(module, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(logs.Entries.Count(entry => entry.Text == couldNotTell), Is.EqualTo(1), "looks at the light");
            Assert.That(_hardware.StillsStarted, Is.EqualTo(1), "the start's own still alone");
        });
    }

    /// <summary>
    /// The Eye on the real camera's driver as its settings compose it, over the test's pretend hardware, sensors and
    /// event flow, with these arguments.
    /// </summary>
    private DeviceHostBuilder Composed(params string[] args) =>
        CameraComposition
            .Compose(CompleteCamera.Arguments(["--Composition:Camera=Real", FixedEye.NoHead, .. args]), _flow)
            .WithCameraHardware(() => _hardware)
            .WithPresenceSensor(_presence);

    /// <summary>The state this device is in now.</summary>
    private static OperatingState StateOf(DeviceHost service) =>
        service.Services.GetRequiredService<CameraStates>().Current;

    /// <summary>Waits, in real time, until the device is in this state.</summary>
    private static Task ReachedAsync(DeviceHost service, OperatingState state) =>
        ControllerRig.UntilAsync(() => StateOf(service) == state, $"The Eye's {state}");

    /// <summary>Asks for a picture over MCP; a call that never answers fails the test.</summary>
    private static async Task<CallToolResult> CaptureAsync(McpClient client) =>
        await client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire()).AsTask().WaitAsync(Patience);

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult? result) =>
        string.Concat(result?.Content.OfType<TextContentBlock>().Select(block => block.Text) ?? []);

    /// <summary>Lights that are ok and always dark, so the Eye has a reason to look at how light it is.</summary>
    private sealed class DarkLights : IInfraredLights, IQualifies
    {
        /// <summary>Proves itself at once.</summary>
        public Task QualifyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>Always ok.</summary>
        public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PartHealth>>([PartHealth.Ok(DevicePart.InfraredLights)]);

        /// <summary>Never lit in this test, since the driver can't tell that it is dark.</summary>
        public Task TurnOnAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        /// <summary>Dark already.</summary>
        public Task TurnOffAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>Always dark.</summary>
        public Task<LightsOutput> ReadOutputAsync(CancellationToken cancellationToken) =>
            Task.FromResult(LightsOutput.Off);

        /// <summary>Not asked in this test.</summary>
        public LightsSample ReadLatest() => throw new NotSupportedException();

        /// <summary>Nothing is lit, so there is nothing to hold dark.</summary>
        public void AssertInhibit()
        {
        }

        /// <summary>Stops at once.</summary>
        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
