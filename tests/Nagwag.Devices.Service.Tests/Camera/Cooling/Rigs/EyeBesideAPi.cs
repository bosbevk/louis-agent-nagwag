using LouisAgent.Choices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Camera.Heat;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Trials;
using Nagwag.Devices.Service.Tests.Control.Presence;
using Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.Hosting.WithoutMotors;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.Camera.Cooling.Rigs;

/// <summary>
/// The Eye as the program puts it together on its real camera's driver, over pretend single stills, beside a Pi and a
/// camera's switch the test shows warm, cool, on or off. Its own watch goes round, and its clock moves only when a test
/// moves it, never past a round that is still under way.
/// </summary>
internal sealed class EyeBesideAPi : IAsyncDisposable
{
    /// <summary>An Eye with a real camera, on the bench, where a caller may have a photo in Watching.</summary>
    private static readonly string[] RealCamera =
        ["--Composition:Camera=Real", FixedEye.NoHead, "--Bench:PicturesInWatching=True"];

    private readonly DeadlineClock _clock = new(new DateTimeOffset(2026, 12, 27, 21, 0, 0, TimeSpan.Zero));
    private readonly DeviceHost _service;
    private readonly DeviceSteps _steps;
    private McpClient _client = null!;

    /// <summary>An Eye not started yet, with these settings beside its own.</summary>
    private EyeBesideAPi(string[] settings)
    {
        string[] all = [.. RealCamera, .. settings];
        _service = CameraComposition.Compose(CompleteCamera.Arguments(all), new PretendEventFlow())
            .WithCameraHardware(() => Stills)
            .WithPresenceSensor(Presence)
            .WithWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services => services
                    .AddSingleton<TimeProvider>(_clock)
                    .AddSingleton<IPiThermometer>(Pi)
                    .AddSingleton<ICameraPower>(Power)
                    .AddSingleton<ILogger<EventLedger>>(LedgerLogger)))
            .Build();
        _steps = new DeviceSteps(_clock, _service.Services);
    }

    /// <summary>The thermometer in the Pi's chip.</summary>
    public PretendPiThermometer Pi { get; } = new();

    /// <summary>The switch of the camera's power, off until a test shows it on.</summary>
    public PretendCameraPower Power { get; } = new();

    /// <summary>The pretend single stills, which count what is asked of them.</summary>
    public PretendCameraHardware Stills { get; } = new();

    /// <summary>The radar and the heat sensor, sensing nobody until a test says.</summary>
    public FailingPresence Presence { get; } = new();

    /// <summary>What the Eye wrote of the events it opened.</summary>
    public RecordingLogger<EventLedger> LedgerLogger { get; } = new();

    /// <summary>The time its clock shows.</summary>
    public DateTimeOffset Now => _clock.GetUtcNow();

    /// <summary>The state it is in now.</summary>
    public OperatingState State => Part<CameraStates>().Current;

    /// <summary>What the register says of the camera's module.</summary>
    public PartHealth Module =>
        Part<HealthRegister>().Parts.Single(health => health.Part == DevicePart.CameraModule);

    /// <summary>How many pictures it keeps.</summary>
    public int PicturesKept => Part<FrameStore>().Count;

    /// <summary>
    /// Starts it beside a Pi this warm, or one nobody can read, and waits for its first state. Its stills may fail from
    /// the start, and it may be given settings of the test's own.
    /// </summary>
    public static async Task<EyeBesideAPi> StartAsync(double? piCelsius, OperatingState first = OperatingState.Watching,
        CameraCause? failing = null, string[]? settings = null)
    {
        var eye = new EyeBesideAPi(settings ?? []);
        if (piCelsius is { } celsius) eye.Pi.Show(celsius);
        else eye.Pi.Refuse();
        if (failing is { } cause) eye.Stills.Fail(cause);

        var server = InMemoryDeviceHost.TellAddresses(eye._service, InMemoryDeviceHost.LoopbackAddresses);
        await eye._service.StartAsync().WaitAsync(TrialRig.Patience);
        await eye.ReachesAsync(first);
        eye._client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(TrialRig.Patience);
        return eye;
    }

    /// <summary>Waits, in real time, until it is in this state.</summary>
    public Task ReachesAsync(OperatingState state) => TrialRig.UntilAsync(() => State == state, $"The Eye's {state}");

    /// <summary>
    /// Lets this much time pass in the device's steps, and waits for each round of the watch over the camera's heat.
    /// </summary>
    public async Task PassTimeAsync(TimeSpan time)
    {
        for (var passed = TimeSpan.Zero; passed < time; passed += DeviceSteps.Length)
            await StepAsync();
    }

    /// <summary>Lets time pass, this long at most, until there are this many stills, and says how much did.</summary>
    public async Task<TimeSpan> PassTimeUntilAsync(int stills, TimeSpan atMost)
    {
        var passed = TimeSpan.Zero;
        for (; Stills.StillsStarted < stills && passed < atMost; passed += DeviceSteps.Length)
            await StepAsync();

        Assert.That(Stills.StillsStarted, Is.EqualTo(stills), $"stills within {atMost}");
        return passed;
    }

    /// <summary>Asks for a photo over MCP, as an agent would.</summary>
    public async Task<CallToolResult> AskForAPhotoAsync() =>
        await _client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire()).AsTask().WaitAsync(TrialRig.Patience);

    /// <summary>Asks its sensors who is there, over MCP, as an agent would.</summary>
    public async Task<CallToolResult> AskWhoIsThereAsync() =>
        await _client.CallToolAsync(DeviceTool.MotionGetPresence.Wire()).AsTask().WaitAsync(TrialRig.Patience);

    /// <summary>Its health page, read over MCP as a caller reads it.</summary>
    public Task<HealthReply> PageAsync() => UncountedDrive.ReadPageAsync(_client).WaitAsync(TrialRig.Patience);

    /// <summary>Asks every driver how its parts are, at once, and gives what the camera's module says.</summary>
    public async Task<PartHealth> CheckTheModuleAsync()
    {
        await Part<HealthRegister>().RefreshAsync(CancellationToken.None);
        return Module;
    }

    /// <summary>
    /// Asks the camera's driver itself for a photo, as a call does that was let in just before the Eye went to Fault,
    /// and gives what the register says of the module by that call alone.
    /// </summary>
    public async Task<PartHealth> AskTheDriverForAPhotoAsync()
    {
        var asked = Part<PartCalls>().RunAsync([DevicePart.CameraModule],
            calledOff => Part<ICamera>().CaptureAsync(PictureRequest.Usual, calledOff), CancellationToken.None);
        Assert.That(await asked.ContinueWith(ended => ended.Exception?.InnerException).WaitAsync(TrialRig.Patience),
            Is.TypeOf<PartFailedException>(), "the driver refuses the photo");
        return Module;
    }

    /// <summary>Moves the clock by the smallest step there is, after which nothing new is due.</summary>
    public void MoveATick() => _clock.Advance(TimeSpan.FromTicks(1));

    /// <summary>Closes the client, then stops the Eye.</summary>
    public async ValueTask DisposeAsync()
    {
        await _client.DisposeAsync();
        await _service.DisposeAsync();
    }

    /// <summary>Takes one step, and waits for the watch's round when one is due in it.</summary>
    private Task StepAsync()
    {
        // The two reads of a round have the same deadline, so a round has set two more once it is through with both.
        var readDeadline = PiTemperatureLimits.ReadDeadline;
        int set = _clock.CountSet(readDeadline);
        return _steps.TakeAsync(() => _steps.IsARoundDue
            ? DeviceSteps.BecomesAsync(() => _clock.CountSet(readDeadline) >= set + 2 && !_clock.Runs(readDeadline),
                "The watch's next round")
            : Task.CompletedTask);
    }

    /// <summary>One of the Eye's own parts, as its container holds it.</summary>
    private TPart Part<TPart>()
        where TPart : notnull => _service.Services.GetRequiredService<TPart>();
}
