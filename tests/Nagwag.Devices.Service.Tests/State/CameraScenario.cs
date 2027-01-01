using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Kept;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control.Presence;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.Hosting.Fakes;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.State;

/// <summary>
/// A complete camera as its builder makes it, served in memory with the pretend event flow, on a clock that moves only
/// when a test moves it, and with its start held where the service checks its addresses until the test lets it go.
/// </summary>
internal sealed class CameraScenario : IAsyncDisposable
{
    /// <summary>How long a test waits, in real time, for the start to reach its hold or the camera a state.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>How far the clock moves at a time when a test lets time pass: one sample period.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(500);

    private readonly DeviceHost _service;
    private McpClient? _client;

    /// <summary>The service built around the pretend camera, not yet started.</summary>
    public CameraScenario() : this(new PretendCamera())
    {
    }

    /// <summary>The service built around this camera, with these arguments, not yet started.</summary>
    public CameraScenario(ICamera camera, params string[] args) : this(camera, null, static _ => { }, args)
    {
    }

    /// <summary>
    /// The service built around this camera and this speaker, the pretend one left out, with this change to its
    /// services, or the pretend speaker when given none.
    /// </summary>
    private CameraScenario(ICamera camera, ISpeaker? speaker, Action<IServiceCollection> more, string[] args,
        DeadlineClock? clock = null)
    {
        Camera = camera;
        Clock = clock ?? CreateClock();

        // The clock, the thermometer and the hold are given before the builder registers anything, so they are the
        // device's.
        _service = CompleteCamera.Create(camera, Presence, Thermal, speaker ?? Speaker, Flow, args)
            .WithWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddSingleton<TimeProvider>(Clock);
                    services.AddSingleton<IPiThermometer>(Thermometer);
                    services.AddSingleton<IHostedService>(Held);
                    more(services);
                }))
            .Build();
    }

    /// <summary>
    /// A scenario around the pretend camera whose service also serves this resource, beside the camera's own, for a
    /// test of what the service does with a resource it has no rule for.
    /// </summary>
    public static CameraScenario Serving(McpServerResource extra) =>
        new(new PretendCamera(), null, services => services.AddOptions<McpServerOptions>()
            .Configure(server => (server.ResourceCollection ??= []).Add(extra)), []);

    /// <summary>
    /// A scenario around this camera and this speaker, with these arguments, whose every log, the MCP SDK's too, these
    /// logs keep, for a test of what reaches a log.
    /// </summary>
    public static CameraScenario Logged(
        ICamera camera, ISpeaker speaker, ILoggerProvider logs, params string[] args) =>
        new(camera, speaker, services => services.AddSingleton(logs), args);

    /// <summary>
    /// A scenario with fast photos on, whose pretend camera runs on the device's own clock, with these arguments too.
    /// </summary>
    public static CameraScenario WithFastPhotos(params string[] args) => WithFastPhotos(static _ => { }, args);

    /// <summary>The same, whose every log these logs keep.</summary>
    public static CameraScenario WithFastPhotos(ILoggerProvider logs) =>
        WithFastPhotos(services => services.AddSingleton(logs), []);

    private static CameraScenario WithFastPhotos(Action<IServiceCollection> fit, string[] args)
    {
        var clock = CreateClock();
        string[] all = ["--CameraFeed:KeepOpen=True", "--CameraFeed:FastPhotos=True", .. args];
        return new CameraScenario(new PretendCamera { Clock = clock }, null, fit, all, clock);
    }

    /// <summary>The clock the whole device runs on, which knows the calls still at work.</summary>
    public DeadlineClock Clock { get; }

    /// <summary>The camera the service turns.</summary>
    public ICamera Camera { get; }

    /// <summary>The pretend presence sensor, which the test makes sense someone, or fail.</summary>
    public FailingPresence Presence { get; } = new();

    /// <summary>The pretend thermal sensor, which a test may fail.</summary>
    public PretendThermalSensor Thermal { get; } = new();

    /// <summary>The pretend speaker, which a test may fail.</summary>
    public PretendSpeaker Speaker { get; } = new();

    /// <summary>The pretend thermometer in the Pi's chip, which a test may fail or hang.</summary>
    public PretendPiThermometer Thermometer { get; } = new();

    /// <summary>The pretend event flow, which the test speaks through for the brain.</summary>
    public PretendEventFlow Flow { get; } = new();

    /// <summary>The test server the service runs on, for a request whose every header the test sets.</summary>
    public TestServer Server => (TestServer)_service.Services.GetRequiredService<IServer>();

    /// <summary>The client connected to the service's /mcp, once the service has started.</summary>
    public McpClient Client => _client ?? throw new InvalidOperationException("The scenario hasn't started.");

    /// <summary>The work that holds the service's start before its address check.</summary>
    public HeldStart Held { get; } = new();

    /// <summary>The settings the service runs with, which a test may change while it runs.</summary>
    public IConfiguration Settings => _service.Services.GetRequiredService<IConfiguration>();

    /// <summary>The camera's state, as the service keeps it.</summary>
    public CameraStates States => _service.Services.GetRequiredService<CameraStates>();

    /// <summary>The service's health register, where a test marks a part down.</summary>
    public HealthRegister Register => _service.Services.GetRequiredService<HealthRegister>();

    /// <summary>The pictures the device keeps.</summary>
    public FrameStore Frames => _service.Services.GetRequiredService<FrameStore>();

    /// <summary>The photos the device keeps for a watch, on a device with fast photos.</summary>
    public KeptPictures KeptPhotos => _service.Services.GetRequiredService<KeptPictures>();

    /// <summary>Where the device's pictures are read, to find a picture's id in its link.</summary>
    public FrameAddress FrameAddress => _service.Services.GetRequiredService<FrameAddress>();

    /// <summary>How the camera's module is doing, as the service's register holds it.</summary>
    public PartCondition CameraModule =>
        Register.Parts.Single(health => health.Part == DevicePart.CameraModule).Condition;

    /// <summary>The controller's run, once the service has started it.</summary>
    public Task? Controller =>
        _service.Services.GetServices<IHostedService>().OfType<CameraController>().SingleOrDefault()?.ExecuteTask;

    /// <summary>
    /// Tells the test server it stands for these addresses, starts the service, and waits until its start is held;
    /// answers the start, which goes on once the hold is let go.
    /// </summary>
    public async Task<Task> StartHeldAsync(params string[] addresses)
    {
        InMemoryDeviceHost.TellAddresses(_service, addresses);
        var starting = _service.StartAsync();
        await Held.Reached.WaitAsync(Patience);
        return starting;
    }

    /// <summary>
    /// Starts the service on the loopback addresses, lets its start go on, waits for the camera to watch, and
    /// connects a client.
    /// </summary>
    public async Task StartWatchingAsync()
    {
        var starting = await StartHeldAsync(InMemoryDeviceHost.LoopbackAddresses);
        Held.Release();
        await starting.WaitAsync(Patience);
        await UntilAsync(OperatingState.Watching);

        _client = await InMemoryDeviceHost.ConnectAsync(Server);
    }

    /// <summary>Starts the camera watching, then walks it to Detection.</summary>
    public async Task StartInDetectionAsync()
    {
        await StartWatchingAsync();
        await WalkToDetectionAsync();
    }

    /// <summary>
    /// A scenario around this camera, with these arguments, started in Detection, where a caller may pan; for a test
    /// whose proof that a request was served is the camera turning.
    /// </summary>
    public static async Task<CameraScenario> InDetectionAsync(ICamera camera, params string[] args)
    {
        var scenario = new CameraScenario(camera, args);
        await scenario.StartInDetectionAsync();
        return scenario;
    }

    /// <summary>
    /// From Watching, the radar sees someone and a sample period passes, so the camera is in Detection before its
    /// sweep turns it. The clock then stands still, and so does the state.
    /// </summary>
    public async Task WalkToDetectionAsync()
    {
        Presence.Sense(new PresenceReading(new RadarReading(true, 4), new HeatReading(false)));
        await PassTimeAsync(TimeSpan.FromMilliseconds(500));
        await UntilAsync(OperatingState.Detection);
    }

    /// <summary>Starts the camera watching, then the brain asks for an alert, which takes the camera to it.</summary>
    public async Task StartInAlertAsync()
    {
        await StartWatchingAsync();
        Flow.Send(new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Request));
        await UntilAsync(OperatingState.Alert);
    }

    /// <summary>Starts the camera in this state, one of the three a test reaches with no event of its own.</summary>
    public Task StartInAsync(OperatingState state) =>
        state switch
        {
            OperatingState.Watching => StartWatchingAsync(),
            OperatingState.Detection => StartInDetectionAsync(),
            OperatingState.Alert => StartInAlertAsync(),
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
        };

    /// <summary>Waits, in real time, for the camera to reach this state, without moving the clock.</summary>
    public async Task UntilAsync(OperatingState state)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (States.Current != state)
        {
            if (patience.IsCancellationRequested)
                Assert.Fail($"The camera stayed in {States.Current} and never reached {state}.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }

    /// <summary>Lets this much time pass, a sample period at a time.</summary>
    public async Task PassTimeAsync(TimeSpan time)
    {
        for (var passed = TimeSpan.Zero; passed < time; passed += Tick)
        {
            Clock.Advance(Tick);
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }

    /// <summary>A clock that stands still on an evening in December.</summary>
    private static DeadlineClock CreateClock() => new(new DateTimeOffset(2026, 12, 7, 21, 0, 0, TimeSpan.Zero));

    /// <summary>Lets go of a hold still in place, closes the client, then stops the service.</summary>
    public async ValueTask DisposeAsync()
    {
        Held.Release();
        if (_client is not null)
            await _client.DisposeAsync();
        await _service.DisposeAsync();
    }
}
