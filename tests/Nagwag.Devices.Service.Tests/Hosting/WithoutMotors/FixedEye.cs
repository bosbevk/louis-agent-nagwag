using System.Diagnostics;
using LouisAgent.Choices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Presence;
using Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.Hosting.WithoutMotors;

/// <summary>
/// The pretend Eye without motors as its settings compose it, served in memory with the bench's picture switch on, over
/// a camera that keeps every aim it is asked for. Its clock moves only when a test moves it, and never past a check, a
/// read or a change of state that is still at work.
/// </summary>
internal sealed class FixedEye : IAsyncDisposable
{
    /// <summary>The setting that leaves the head out.</summary>
    public const string NoHead = "--Composition:Head=None";

    /// <summary>How long a call or a change of state may take, in real time.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>One reading of the sensors at the default sample period.</summary>
    private static readonly TimeSpan Sample = new ControllerOptions().PresenceSamplePeriod;

    /// <summary>The deadlines of the calls the device makes by itself: a health check and a read.</summary>
    private static readonly TimeSpan[] Deadlines =
        [new HealthOptions().CheckDeadline, new PresenceOptions().ReadDeadline];

    private readonly DeadlineClock _clock = new(ControllerRig.NineAtNight);
    private readonly RecordingLogger<CameraController> _controllerLogger = new();
    private readonly DeviceHost _service;
    private readonly TestServer _server;
    private McpClient? _client;

    /// <summary>The Eye, not started yet.</summary>
    public FixedEye()
    {
        // The part fitted last wins, so the test's own camera and sensors take the place of the composition's.
        string[] args = [NoHead, "--Bench:PicturesInWatching=True"];
        _service = CameraComposition.Compose(CompleteCamera.Arguments(args), new PretendEventFlow())
            .WithWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services => services
                    .AddSingleton<TimeProvider>(_clock)
                    .AddSingleton<IPiThermometer>(new PretendPiThermometer())
                    .AddSingleton<ILogger<CameraController>>(_controllerLogger)))
            .WithCamera(Camera)
            .WithPresenceSensor(Presence)
            .Build();
        _server = InMemoryDeviceHost.TellAddresses(_service, InMemoryDeviceHost.LoopbackAddresses);
    }

    /// <summary>Its camera, which answers for its module alone.</summary>
    public CameraWithReach Camera { get; } = CameraWithReach.WithoutMotors();

    /// <summary>Its radar and heat sensor, sensing nobody until a test says.</summary>
    public FailingPresence Presence { get; } = new();

    /// <summary>What its service is made of.</summary>
    public IServiceProvider Services => _service.Services;

    /// <summary>The state it is in now.</summary>
    public OperatingState State => Services.GetRequiredService<CameraStates>().Current;

    /// <summary>The client connected to its /mcp, once it has started.</summary>
    private McpClient Client => _client ?? throw new InvalidOperationException("The Eye hasn't started.");

    /// <summary>Somebody four metres off, in view of both sensors.</summary>
    public static PresenceReading Somebody() => new(new RadarReading(true, 4), new HeatReading(true));

    /// <summary>This part, down since it doesn't answer.</summary>
    public static PartHealth Down(DevicePart part) =>
        new(part, PartCondition.Unavailable, PartReason.NoResponse);

    /// <summary>Starts it, waits until its first check brings this state, and connects a client.</summary>
    public async Task StartAsync(OperatingState first = OperatingState.Watching)
    {
        await _service.StartAsync().WaitAsync(Patience);
        await UntilAsync(first);
        _client = await InMemoryDeviceHost.ConnectAsync(_server).WaitAsync(Patience);
    }

    /// <summary>Waits, in real time, until it is in this state, without moving its clock.</summary>
    public Task UntilAsync(OperatingState state) =>
        ControllerRig.UntilAsync(() => State == state, $"The Eye's {state}");

    /// <summary>The sensors read this for this long, a sample at a time.</summary>
    public async Task ReadForAsync(PresenceReading reading, TimeSpan time)
    {
        for (var passed = TimeSpan.Zero; passed < time; passed += Sample)
            await ReadOnceAsync(reading);
    }

    /// <summary>The sensors read this until it is in this state, for at most this long by its own clock.</summary>
    public async Task ReadUntilAsync(PresenceReading reading, OperatingState state, TimeSpan most)
    {
        for (var passed = TimeSpan.Zero; State != state; passed += Sample)
        {
            Assert.That(passed, Is.LessThan(most), $"The Eye stayed in {State} and never reached {state}.");
            await ReadOnceAsync(reading);

            // The controller hears of the reading a moment after it was taken.
            await Task.Delay(TimeSpan.FromMilliseconds(5));
        }
    }

    /// <summary>Every driver is asked how its parts are, at once.</summary>
    public Task CheckAsync() =>
        _service.Services.GetRequiredService<HealthRegister>().RefreshAsync(CancellationToken.None);

    /// <summary>Its health page, read over MCP as a caller reads it.</summary>
    public Task<HealthReply> PageAsync() => UncountedDrive.ReadPageAsync(Client).WaitAsync(Patience);

    /// <summary>Calls this tool as an agent would; a call that never answers fails the test.</summary>
    public async Task<CallToolResult> CallAsync(DeviceTool tool, Dictionary<string, object?>? arguments = null) =>
        await Client.CallToolAsync(tool.Wire(), arguments).AsTask().WaitAsync(Patience);

    /// <summary>Closes the client, then stops the Eye.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_client is not null)
            await _client.DisposeAsync();
        await _service.DisposeAsync();
    }

    /// <summary>
    /// One sample period passes, and it waits until the sensors have been read in it. It fails once the Eye has tried
    /// to turn its camera.
    /// </summary>
    private async Task ReadOnceAsync(PresenceReading reading)
    {
        // Asked before the wait, since the rest after a turn that failed can look like a call that never ends.
        Assert.That(Camera.AimsAsked, Is.Empty, $"The Eye tried to turn in {State}, and it has no head.");
        await UntilNowAsync(() => !Deadlines.Any(_clock.Runs), "The end of the call at work");

        // Ten minutes pass here in a tenth of a second, so a controller that lost its turn for that long would only
        // begin to recover as they end.
        var controller = Services.GetRequiredService<ControlQueue>();
        var states = Services.GetRequiredService<CameraStates>();
        await UntilNowAsync(ControllerRig.QueueALateInput(controller, states, _controllerLogger),
            "The end of the controller's work");
        await ControllerRig.UntilTimersRanAsync(_clock);
        Presence.Sense(reading);
        var taken = Presence.Taken;
        _clock.Advance(Sample);
        await UntilNowAsync(() => Presence.Taken > taken, "The next reading");
    }

    /// <summary>Waits until this holds, yielding instead of sleeping, since minutes are hundreds of readings.</summary>
    private static async Task UntilNowAsync(Func<bool> holds, string what)
    {
        var waited = Stopwatch.StartNew();
        while (!holds())
        {
            Assert.That(waited.Elapsed, Is.LessThan(Patience), $"{what} never came.");
            await Task.Yield();
        }
    }
}
