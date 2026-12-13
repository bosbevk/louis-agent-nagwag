using System.Text.Json;
using System.Threading.Channels;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.GateLog;
using Nagwag.Devices.Service.Messages.GateLog.Holes;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Storage.Testing;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Lights;

/// <summary>
/// On the whole service, with the pretend lights behind their real driver and the camera's own permissions: a caller's
/// off is never cut off by a change of state, so one that fails after it is answered as the lights' failure, never
/// "ask again"; and a caller's on is bound to its state, so one still waiting for the lights' turn is asked again the
/// moment its state ends. Another caller's off, held in its switch, holds the turn; the state is changed by an alert
/// request from the board.
/// </summary>
[NonParallelizable]
public sealed class LightsLeaseTests
{
    /// <summary>The area every test's camera watches, as the complete camera's arguments set it.</summary>
    private const string Area = "front-yard";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static readonly string Tool = DeviceTool.InfraredSetIllumination.Wire();

    private string _folder = null!;
    private FolderPlatform _platform = null!;
    private PretendLightsHardware _hardware = null!;
    private PretendPresenceSensor _presence = null!;
    private PretendEventFlow _flow = null!;
    private FakeTimeProvider _clock = null!;
    private RecordingLogs _logs = null!;
    private Channel<DeviceAction> _admitted = null!;
    private InMemoryDeviceService _device = null!;

    /// <summary>
    /// The camera served in memory with its lights' history installed, watching, its lights qualified and ok, and an
    /// inner filter that notes each call the gate let in.
    /// </summary>
    [SetUp]
    public async Task StartWatchingAsync()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-lights-lease-").FullName;
        _platform = new FolderPlatform();
        await CameraCompositionTests.InstallAsync(_folder, _platform);
        _hardware = new PretendLightsHardware();
        _presence = new PretendPresenceSensor();
        _flow = new PretendEventFlow();
        _clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 12, 21, 0, 0, TimeSpan.Zero));
        _logs = new RecordingLogs();
        _admitted = Channel.CreateUnbounded<DeviceAction>();

        _device = await InMemoryDeviceService.StartAsync(builder => builder
                .WithCamera(new PretendCamera())
                .WithPresenceSensor(_presence)
                .WithThermalSensor(new PretendThermalSensor())
                .WithSpeaker(new PretendSpeaker())
                .WithEventFlow(_flow)
                .WithInfraredLights(inputs => new InfraredLightsDriver(_hardware, inputs.History, inputs.Journal,
                    inputs.Time))
                .WithHistoryWriter(_platform.CreateWriter)
                .WithWebHost(web => web.ConfigureServices(services =>
                {
                    services.AddSingleton<TimeProvider>(_clock);
                    services.AddSingleton<ILoggerProvider>(_logs);
                    // Configured after every other option, so the filter stands inside the gate and sees what it
                    // let in.
                    services.PostConfigure<McpServerOptions>(server =>
                        server.Filters.Request.CallToolFilters.Add(NoteAdmitted));
                })), $"--Lights:HistoryFolder={_folder}");

        var ok = PartHealth.Ok(DevicePart.InfraredLights);
        await UntilAsync(() => States.Current == Watching && LightsIn(Register) == ok, "watching with the lights ok");
    }

    /// <summary>The service, the folder and the platform go with the test.</summary>
    [TearDown]
    public async Task StopAsync()
    {
        await _device.DisposeAsync();
        _logs.Dispose();
        _platform.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>
    /// A caller's off let in while Watching waits for the turn another off holds; the camera goes to Alert, the turn is
    /// let go, and the waiting off switches and fails to prove the output dark. The lights are switched off and held
    /// dark, the caller hears the device's one fixed failure, never "ask again", the gate logs the lights' code once
    /// with no cut-off, and the health, once the lights answer it, reads them unavailable for no_response, the fault
    /// the off kept, ahead of its inhibit.
    /// </summary>
    [Test]
    public async Task ACallersOff_FailingAfterItsStateEnded_IsTheLightsFailure_NeverAskAgain()
    {
        var first = _hardware.Hold(LightsCall.Switch);
        var holding = CallAsync(LightsOutput.Off);
        await first.Reached.WaitAsync(Patience);
        await NextAdmittedAsync();
        var waiting = CallAsync(LightsOutput.Off);
        await NextAdmittedAsync();

        await AlertAsync();
        var second = _hardware.Hold(LightsCall.Switch);
        first.Release();
        var held = await holding.WaitAsync(Patience);
        await Task.WhenAny(second.Reached, waiting).WaitAsync(Patience);
        var switched = second.Reached.IsCompleted;
        if (switched)
            _hardware.Fail(LightsCall.ReadOutput);
        second.Release();
        var result = await waiting.WaitAsync(Patience);
        await Register.RefreshAsync(CancellationToken.None);
        var health = await LightsHealthReadAsync();

        var expected = $"An error occurred invoking '{Tool}': {MessageText.Template(GateToolMessage.ToolFailed)}";
        var partFailed = new ToolPartFailedHoles(Tool, PartReason.NoResponse.Wire());
        Assert.Multiple(() =>
        {
            Assert.That(held.IsError, Is.Not.True, TextOf(held));
            Assert.That(switched, Is.True, "the waiting off never switched");
            Assert.That(_hardware.IsLit, Is.False);
            Assert.That(_hardware.IsInhibited, Is.True);
            Assert.That(TextOf(result), Is.EqualTo(expected));
            Assert.That(GateLines(),
                Is.EqualTo(new[]
                {
                    (LogLevel.Warning, MessageText.Format(GateLogMessage.ToolPartFailed, partFailed))
                }));
            Assert.That(health, Is.EqualTo(("unavailable", "no_response")));
        });
    }

    /// <summary>
    /// A caller's on let in during Verification waits for the turn another off holds; the camera goes to Alert, and the
    /// on is answered "ask again" at once, before the turn is let go, the gate logging its cut-off; nothing is lit.
    /// </summary>
    [Test]
    public async Task ACallersOn_WaitingForTheTurn_IsAskedAgainTheMomentItsStateEnds()
    {
        await WalkToVerificationAsync();
        var first = _hardware.Hold(LightsCall.Switch);
        var holding = CallAsync(LightsOutput.Off);
        await first.Reached.WaitAsync(Patience);
        await NextAdmittedAsync();
        var waiting = CallAsync(LightsOutput.On);
        await NextAdmittedAsync();

        await AlertAsync();
        var answeredFirst = await Task.WhenAny(waiting, Task.Delay(Patience)) == waiting;
        first.Release();
        await holding.WaitAsync(Patience);
        var result = await waiting.WaitAsync(Patience);

        var cutOff = new CallCutOffHoles(Tool, Verification);
        Assert.Multiple(() =>
        {
            Assert.That(answeredFirst, Is.True, "the on was answered only once the turn was let go");
            Assert.That(TextOf(result), Is.EqualTo(MessageText.Template(GateToolMessage.StateChangedDuringCall)));
            Assert.That(GateLines(),
                Is.EqualTo(new[] { (LogLevel.Information, MessageText.Format(GateLogMessage.CallCutOff, cutOff)) }));
            Assert.That(_hardware.IsLit, Is.False);
        });
    }

    /// <summary>The camera's state, as the service keeps it.</summary>
    private CameraStates States => _device.Services.GetRequiredService<CameraStates>();

    /// <summary>The service's health register.</summary>
    private HealthRegister Register => _device.Services.GetRequiredService<HealthRegister>();

    /// <summary>
    /// The filter inside the gate: notes the action of each call the gate let in, then lets the call go on.
    /// </summary>
    private McpRequestHandler<CallToolRequestParams, CallToolResult> NoteAdmitted(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        (call, cancellationToken) =>
        {
            if (AdmittedCall.ActionOf(call) is { } action)
                _admitted.Writer.TryWrite(action);
            return next(call, cancellationToken);
        };

    /// <summary>Waits until the gate has let in one more call.</summary>
    private async Task NextAdmittedAsync() => await _admitted.Reader.ReadAsync().AsTask().WaitAsync(Patience);

    /// <summary>Calls the lights' tool asking for this output, as the brain would.</summary>
    private Task<CallToolResult> CallAsync(LightsOutput output)
    {
        var arguments = new Dictionary<string, object?> { ["output"] = output.Wire() };
        return _device.Client.CallToolAsync(Tool, arguments).AsTask();
    }

    /// <summary>The board asks for an alert, and the camera goes to it.</summary>
    private async Task AlertAsync()
    {
        _flow.Send(new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Request));
        await UntilAsync(() => States.Current == Alert, "the alert");
    }

    /// <summary>
    /// From Watching, the radar sees someone for a sample period, and once the event is open the board accepts it, so
    /// the camera is in Verification; the clock then stands still.
    /// </summary>
    private async Task WalkToVerificationAsync()
    {
        _presence.Sense(new PresenceReading(new RadarReading(true, 4), new HeatReading(false)));
        _clock.Advance(TimeSpan.FromMilliseconds(500));
        // The camera's state changes first and the ledger opens the event a moment later, so we wait for both.
        var ledger = _device.Services.GetRequiredService<EventLedger>();
        await UntilAsync(() => States.Current == Detection && ledger.Driving.HasValue, "Detection with its event open");

        var visit = ledger.Driving!.Value;
        _flow.Send(new FlowInput.EventOutcome(visit, Area, OutcomeKind.Accepted));
        await UntilAsync(() => States.Current == Verification, "Verification");
    }

    /// <summary>The lights' condition and reason as nagwag://health reads them.</summary>
    private async Task<(string? Condition, string? Reason)> LightsHealthReadAsync()
    {
        var read = await _device.Client.ReadResourceAsync(HealthResource.Address).AsTask().WaitAsync(Patience);
        var reply = JsonElement.Parse(((TextResourceContents)read.Contents.Single()).Text);
        var lights = reply.GetProperty("parts").EnumerateArray()
            .Single(part => part.GetProperty("part").GetString() == DevicePart.InfraredLights.Wire());
        return (lights.GetProperty("condition").GetString(), lights.GetProperty("reason").GetString());
    }

    /// <summary>The lines the gate itself logged.</summary>
    private List<(LogLevel Level, string Text)> GateLines() =>
    [
        .. _logs.Entries.Where(line => line.Category == typeof(ToolGate).FullName)
            .Select(line => (line.Level, line.Text))
    ];

    /// <summary>Waits, in real time, until the condition holds, failing once the test's patience runs out.</summary>
    private static async Task UntilAsync(Func<bool> holds, string what)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (patience.IsCancellationRequested)
                Assert.Fail($"Never reached: {what}.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }

    /// <summary>The lights' health as the register holds it now.</summary>
    private static PartHealth LightsIn(HealthRegister register) =>
        register.Parts.Single(health => health.Part == DevicePart.InfraredLights);

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
