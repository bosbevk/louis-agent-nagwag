using System.Diagnostics;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Trials;
using Nagwag.Devices.Service.Tests.Camera.Trials.Returns;
using Nagwag.Devices.Service.Tests.Control;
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
    /// <summary>How far the clock moves at a time: one sample period of the sensors.</summary>
    private static readonly TimeSpan SamplePeriod = TimeSpan.FromMilliseconds(500);

    /// <summary>How far apart the Pi's readings are, and the looks at the camera's power.</summary>
    private static readonly TimeSpan Round = TimeSpan.FromSeconds(10);

    private readonly RecordingLogger<CameraLog> _log = new();
    private readonly CameraHeat _heat;
    private readonly PretendCameraFeedPort _port;
    private CameraDriver _driver = null!;
    private InMemoryDeviceHost _device = null!;
    private TimeSpan _passed;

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

    /// <summary>How often the log told that the camera took a photo for itself.</summary>
    public int CoolingPhotosTold =>
        _log.Lines.Count(line => line.Text == MessageText.Template(CameraMessage.CoolingPhotoTaken));

    /// <summary>The clock the whole device runs on.</summary>
    private DeadlineClock Clock { get; } = new(new DateTimeOffset(2026, 12, 27, 21, 0, 0, TimeSpan.Zero));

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

        await TrialRig.UntilAsync(() => scenario.State == OperatingState.Fault, "The device's Fault");
        Assert.That(scenario.Module, Is.EqualTo(TrialRig.Down(PartReason.Overheated)), "it is too hot at the start");
        scenario.GoRound();
        return scenario;
    }

    /// <summary>
    /// Lets this much time pass, a sample period at a time and a round of the heat's every 10 seconds, and waits for
    /// each reading of the sensors, each health check and a trial under way before the clock moves on.
    /// </summary>
    public async Task PassTimeAsync(TimeSpan time)
    {
        var readDeadline = Part<IOptions<PresenceOptions>>().Value.ReadDeadline;
        var checkDeadline = Part<IOptions<HealthOptions>>().Value.CheckDeadline;
        var trialDeadline = Part<IOptions<CameraOptions>>().Value.CaptureDeadline;
        for (var end = _passed + time; _passed < end;)
        {
            await ControllerRig.UntilTimersRanAsync(Clock);
            int read = Clock.CountSet(readDeadline);
            Clock.Advance(SamplePeriod);
            _passed += SamplePeriod;
            if (_passed.Ticks % Round.Ticks == 0) GoRound();

            await BecomesAsync(() => Clock.CountSet(readDeadline) > read && !Clock.Runs(readDeadline),
                "The sensors' next reading");
            await BecomesAsync(() => !Clock.Runs(checkDeadline), "The end of the health checks");
            await BecomesAsync(() => !Clock.Runs(trialDeadline), "The end of the camera's trial");
        }
    }

    /// <summary>
    /// Waits until this holds, in real time. It yields instead of sleeping, since ten minutes are hundreds of steps.
    /// </summary>
    private static async Task BecomesAsync(Func<bool> holds, string what)
    {
        var waited = Stopwatch.StartNew();
        while (!holds())
        {
            Assert.That(waited.Elapsed, Is.LessThan(TrialRig.Patience), $"{what} never came.");
            await Task.Yield();
        }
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
