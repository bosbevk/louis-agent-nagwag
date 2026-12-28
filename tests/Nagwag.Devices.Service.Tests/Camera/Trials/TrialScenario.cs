using LouisAgent.Choices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Trials.Returns;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Presence;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.Hosting.Qualification;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.Camera.Trials;

/// <summary>
/// The whole service as its builder makes it, served in memory: a real camera's driver over the pretend hardware and
/// every other part pretend, on a clock that moves only when a test moves it. It sits in Fault for a broken pretend
/// head, where a picture may be asked for, unless a test starts the camera alone, without motors, which watches.
/// </summary>
internal sealed class TrialScenario : IAsyncDisposable
{
    /// <summary>How far the clock moves at a time: one sample period of the sensors.</summary>
    private static readonly TimeSpan SamplePeriod = TimeSpan.FromMilliseconds(500);

    private InMemoryDeviceHost _device = null!;
    private BreakingCamera? _breaking;

    /// <summary>A scenario not started yet.</summary>
    private TrialScenario()
    {
    }

    /// <summary>The clock the whole device runs on.</summary>
    public DeadlineClock Clock { get; } = new(new DateTimeOffset(2026, 12, 24, 21, 0, 0, TimeSpan.Zero));

    /// <summary>The pretend camera module, which a test fails, mends and holds.</summary>
    public PretendCameraHardware Hardware { get; } = new();

    /// <summary>The pretend event flow, which a test speaks through for the board.</summary>
    public PretendEventFlow Flow { get; } = new();

    /// <summary>The pretend lights, which keep what was asked of them.</summary>
    public HeldLights Lights { get; } = new(held: false);

    /// <summary>The pretend radar and heat sensor, sensing nobody, which count their readings.</summary>
    public FailingPresence Presence { get; } = new();

    /// <summary>The device's state now.</summary>
    public OperatingState State => Part<CameraStates>().Current;

    /// <summary>The device's health register.</summary>
    public HealthRegister Register => Part<HealthRegister>();

    /// <summary>What the camera knows of its events and of the alert's causes.</summary>
    public EventLedger Ledger => Part<EventLedger>();

    /// <summary>The pictures the device keeps.</summary>
    public FrameStore Frames => Part<FrameStore>();

    /// <summary>What the register says of the camera's module.</summary>
    public PartHealth Module => Register.Parts.Single(health => health.Part == DevicePart.CameraModule);

    /// <summary>What the ledger logged, a line for each event it opened among it.</summary>
    public RecordingLogger<EventLedger> LedgerLogger { get; } = new();

    /// <summary>What the start's qualification logged.</summary>
    public RecordingLogger<StartupQualification> StartLogger { get; } = new();

    /// <summary>
    /// Starts the service on a broken head, and waits for Fault with the module ok, no picture asked for yet.
    /// </summary>
    public static async Task<TrialScenario> WithAWorkingCameraAsync()
    {
        var scenario = new TrialScenario();
        await scenario.StartAsync(DeviceProfile.Camera,
            builder => builder
                .WithCamera(inputs => new DriverOnAPretendHead(DriverOver(inputs)).WithABrokenHead())
                .WithInfraredLights(_ => scenario.Lights),
            OperatingState.Fault);
        scenario.AssertTheModuleWorks();
        return scenario;
    }

    /// <summary>
    /// Starts the service on the real camera's driver as it is, without motors and with no lights, so only the test and
    /// the trials ask for a picture, and waits for Watching.
    /// </summary>
    public static async Task<TrialScenario> InWatchingAsync()
    {
        var scenario = new TrialScenario();
        await scenario.StartAsync(DeviceProfile.FixedCamera, builder => builder.WithCamera(DriverOver),
            OperatingState.Watching);
        scenario.AssertTheModuleWorks();
        return scenario;
    }

    /// <summary>
    /// Starts the service on that same camera, whose first photo fails, and waits for Fault. The photos go on failing
    /// until the test mends the camera.
    /// </summary>
    public static async Task<TrialScenario> WithAFailedStartAsync()
    {
        var scenario = new TrialScenario();
        scenario.Hardware.Fail(CameraCause.ExitFailed);
        await scenario.StartAsync(DeviceProfile.FixedCamera, builder => builder.WithCamera(DriverOver),
            OperatingState.Fault);
        return scenario;
    }

    /// <summary>A scenario whose camera a test prepares before it starts the service.</summary>
    public static TrialScenario NotStarted() => new();

    /// <summary>
    /// Starts the service on that same camera, lets this held first photo miss the start's deadline, and waits for
    /// Fault with the photo still held.
    /// </summary>
    public async Task StartPastItsDeadlineAsync(HeldCapture late)
    {
        var starting = StartAsync(DeviceProfile.FixedCamera, builder => builder.WithCamera(DriverOver),
            OperatingState.Fault);
        await late.Reached.WaitAsync(TrialRig.Patience);

        // The deadline is set beside the proof, so the clock moves only once both are there.
        var deadline = new QualificationOptions().Deadline;
        await TrialRig.UntilAsync(() => Clock.Runs(deadline), "The start's deadline");
        Clock.Advance(deadline);
        await starting.WaitAsync(TrialRig.Patience);
    }

    /// <summary>
    /// Starts the service on that same camera, which throws something nobody foresaw each time it is asked what it
    /// lost, so its proof breaks before its first photo, and waits for Fault.
    /// </summary>
    public Task StartBrokenAsync()
    {
        _breaking = new BreakingCamera(Hardware);
        return StartAsync(DeviceProfile.FixedCamera,
            builder => builder.WithCamera(inputs => DriverOver(inputs with { Hardware = _breaking })),
            OperatingState.Fault);
    }

    /// <summary>Lets the camera that broke at the start work from now on.</summary>
    public void MendTheBreak() => _breaking?.Mend();

    /// <summary>
    /// Starts the service, waits for Fault with the module ok, then asks for a picture that fails, so the module is
    /// down. The camera works again from then on, unless a test fails or holds it.
    /// </summary>
    public static async Task<TrialScenario> WithAFailedPictureAsync()
    {
        var scenario = await WithAWorkingCameraAsync();
        await scenario.FailAPictureAsync();
        return scenario;
    }

    /// <summary>Asks for a picture that fails, so the module is down, and mends the camera at once.</summary>
    public async Task FailAPictureAsync()
    {
        Hardware.Fail(CameraCause.ExitFailed);
        await AskForAPictureAsync();
        Assert.That(Module, Is.EqualTo(TrialRig.Down(PartReason.HardwareFault)), "the picture failed first");
        Hardware.Mend();
    }

    /// <summary>Asks for a picture over MCP, as an agent would, and answers its words.</summary>
    public async Task<string> AskForAPictureAsync()
    {
        var answer = await _device.Client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire()).AsTask()
            .WaitAsync(TrialRig.Patience);
        return string.Concat(answer.Content.OfType<TextContentBlock>().Select(block => block.Text));
    }

    /// <summary>
    /// Lets this much time pass, a sample period at a time, and fails the test when the sensors aren't read in one of
    /// them, or a health check doesn't end.
    /// </summary>
    public async Task PassTimeAsync(TimeSpan time)
    {
        // Each reading, each health check and each round over the camera's heat is waited for before the clock moves
        // on, so none is ever made late by the test itself.
        var checkDeadline = Part<IOptions<HealthOptions>>().Value.CheckDeadline;
        for (var passed = TimeSpan.Zero; passed < time; passed += SamplePeriod)
        {
            await ControllerRig.UntilTimersRanAsync(Clock);
            var before = Presence.Reads.Reached;
            Clock.Advance(SamplePeriod);
            await TrialRig.UntilAsync(() => Presence.Reads.Reached > before, "The sensors' next reading");
            await TrialRig.UntilAsync(() => !Clock.Runs(checkDeadline), "The end of the health checks");
            await TrialRig.UntilAsync(() => !Clock.Runs(PiTemperatureLimits.ReadDeadline),
                "The end of the round over the camera's heat");
        }
    }

    /// <summary>Closes the client, then stops the service, unless its start failed and there is none.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_device is not null)
            await _device.DisposeAsync();
    }

    /// <summary>
    /// Builds and starts a device of this kind with the camera this fits, and waits until its first check brings this
    /// state.
    /// </summary>
    private async Task StartAsync(
        DeviceProfile kind, Func<DeviceHostBuilder, DeviceHostBuilder> fitTheCamera, OperatingState first)
    {
        _device = await InMemoryDeviceHost.StartAsync(kind, builder => fitTheCamera(builder)
            .WithCameraHardware(() => Hardware)
            .WithPresenceSensor(Presence)
            .WithThermalSensor(new PretendThermalSensor())
            .WithSpeaker(new PretendSpeaker())
            .WithEventFlow(Flow)
            .WithWebHost(web => web.ConfigureServices(services => services
                .AddSingleton<TimeProvider>(Clock)
                .AddSingleton<ILogger<EventLedger>>(LedgerLogger)
                .AddSingleton<ILogger<StartupQualification>>(StartLogger))));

        await ControllerRig.UntilAsync(() => State == first, $"The device's {first}");
    }

    /// <summary>Sees that the camera proved itself at the start, before a test does anything to it.</summary>
    private void AssertTheModuleWorks() =>
        Assert.That(Module, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)), "the module works at the start");

    /// <summary>A real camera's driver, over what the service makes one with.</summary>
    private static CameraDriver DriverOver(CameraInputs inputs)
    {
        var watch = inputs.BuildWatch(new CameraHeat(HeatLimits.Highest, inputs.Time));
        return new CameraDriver(inputs.Hardware, watch, inputs.Journal, inputs.Time);
    }

    /// <summary>One of the service's own parts, as its container holds it.</summary>
    private TPart Part<TPart>()
        where TPart : notnull => _device.Services.GetRequiredService<TPart>();

    /// <summary>
    /// The camera module behind a port that breaks when it is asked what it lost, which no real port may do, until it
    /// is mended.
    /// </summary>
    private sealed class BreakingCamera(ICameraHardware camera) : ICameraHardware
    {
        private volatile bool _isMended;

        /// <summary>Lets it answer from now on.</summary>
        public void Mend() => _isMended = true;

        /// <inheritdoc />
        public bool CanStayOpen => camera.CanStayOpen;

        /// <inheritdoc />
        public CameraHeat? OwnHeat => camera.OwnHeat;

        /// <inheritdoc />
        public bool HoldsAChild => camera.HoldsAChild;

        /// <inheritdoc />
        public CameraLoss? Lost =>
            _isMended ? camera.Lost : throw new InvalidOperationException("nobody foresaw this");

        /// <inheritdoc />
        public CaptureFailedException? FindAnotherProgram() => camera.FindAnotherProgram();

        /// <inheritdoc />
        public Task<CameraStill> ProveAsync(CancellationToken cancellationToken) =>
            camera.ProveAsync(cancellationToken);

        /// <inheritdoc />
        public Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken) =>
            camera.CaptureStillAsync(request, cancellationToken);

        /// <inheritdoc />
        public Task StopAsync() => camera.StopAsync();
    }
}
