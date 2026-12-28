using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Cooling.Rigs;
using Nagwag.Devices.Service.Tests.Camera.Trials;
using Nagwag.Devices.Service.Tests.Camera.Trials.Returns;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.Camera.Cooling;

/// <summary>
/// The whole service, started beside a Pi that was too hot for its camera and is cool right after: the real driver
/// over a camera that can stay open, every other part pretend, on a clock that moves only when a test moves it.
/// </summary>
internal sealed class HotStartScenario : IAsyncDisposable
{
    private readonly RecordingLogger<CameraLog> _log = new();
    private readonly CameraHeat _heat;
    private readonly PretendCameraFeedPort _port;
    private CameraDriver _driver = null!;
    private InMemoryDeviceHost _device = null!;
    private DeviceSteps _steps = null!;

    /// <summary>A scenario not started yet, whose Pi is too hot.</summary>
    private HotStartScenario()
    {
        _heat = new CameraHeat(HeatLimits.Highest, Clock);
        _port = new PretendCameraFeedPort(Clock);
        ReadThePi(HeatLimits.Highest.Pi.Stop);
    }

    /// <summary>The pretend single stills, which count what is asked of them.</summary>
    public PretendCameraHardware Stills { get; } = new();

    /// <summary>The device's state now.</summary>
    public OperatingState State => Part<CameraStates>().Current;

    /// <summary>The pictures the device keeps.</summary>
    public FrameStore Frames => Part<FrameStore>();

    /// <summary>What the register says of the camera's module.</summary>
    public PartHealth Module =>
        Part<HealthRegister>().Parts.Single(health => health.Part == DevicePart.CameraModule);

    /// <summary>The clock the whole device runs on.</summary>
    private DeadlineClock Clock { get; } = new(new DateTimeOffset(2026, 12, 27, 21, 0, 0, TimeSpan.Zero));

    /// <summary>
    /// How often the log told that the camera took a photo for itself, once the camera's every note so far is in it.
    /// </summary>
    public async Task<int> CountCoolingPhotosToldAsync()
    {
        await _driver.NotesWritten.WaitAsync(TrialRig.Patience);
        return _log.Lines.Count(line => line.Text == MessageText.Template(CameraMessage.CoolingPhotoTaken));
    }

    /// <summary>
    /// Starts the service, waits for Fault with the camera too hot, and then lets the Pi be cool and the camera be
    /// seen off for the first time.
    /// </summary>
    public static async Task<HotStartScenario> StartAsync()
    {
        var scenario = new HotStartScenario();
        scenario._device = await InMemoryDeviceHost.StartAsync(builder => builder
            .WithCamera(inputs => new DriverOnAPretendHead(scenario.DriverOver(inputs)))
            .WithCameraHardware(() => new FedCameraHardware(scenario._port, scenario.Stills, scenario._heat,
                FeedLimits.Provisional, scenario.Clock))
            .WithPresenceSensor(new PretendPresenceSensor())
            .WithThermalSensor(new PretendThermalSensor())
            .WithSpeaker(new PretendSpeaker())
            .WithEventFlow(new PretendEventFlow())
            .WithWebHost(web => web.ConfigureServices(services => services
                .AddSingleton<TimeProvider>(scenario.Clock)
                .AddSingleton<ILogger<CameraLog>>(scenario._log))));
        scenario._steps = new DeviceSteps(scenario.Clock, scenario._device.Services);

        await TrialRig.UntilAsync(() => scenario.State == OperatingState.Fault, "The device's Fault");
        Assert.That(scenario.Module, Is.EqualTo(TrialRig.Down(PartReason.Overheated)), "it is too hot at the start");
        scenario.GoRound();
        return scenario;
    }

    /// <summary>
    /// Lets this much time pass in the device's steps, with a round of the heat's every 10 seconds.
    /// </summary>
    public async Task PassTimeAsync(TimeSpan time)
    {
        for (var passed = TimeSpan.Zero; passed < time; passed += DeviceSteps.Length)
            await _steps.TakeAsync(() =>
            {
                if (_steps.IsARoundDue) GoRound();
                return Task.CompletedTask;
            });
    }

    /// <summary>Closes the client, then stops the service.</summary>
    public async ValueTask DisposeAsync() => await _device.DisposeAsync();

    /// <summary>
    /// Goes through one round of the heat's watch: the Pi's chip is cool, and the camera's power is off.
    /// </summary>
    private void GoRound()
    {
        ReadThePi(celsius: 40);
        _driver.TakeRound(_heat.BeginLook(), CameraPowerStatus.Off);
        _heat.HearOfARoundsEnd();
    }

    /// <summary>Tells the camera's heat how warm the Pi's chip is now.</summary>
    private void ReadThePi(double celsius) => _heat.JudgePi(new PiTemperature(celsius, Clock.GetTimestamp()));

    /// <summary>The real camera's driver, over what the service makes one with, told of the same heat.</summary>
    private CameraDriver DriverOver(CameraInputs inputs) =>
        _driver = new CameraDriver(inputs.Hardware, QuietWatch.BuildOver(_heat), inputs.Journal, inputs.Time);

    /// <summary>One of the service's own parts, as its container holds it.</summary>
    private TPart Part<TPart>()
        where TPart : notnull => _device.Services.GetRequiredService<TPart>();
}
