using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Presence.Wiring;
using Nagwag.Devices.Service.Tests.Camera.Cooling;
using Nagwag.Devices.Service.Tests.Hosting.Composition;
using Nagwag.Devices.Service.Tests.Hosting.WithoutMotors;

namespace Nagwag.Devices.Service.Tests.Hosting.Fitting.Checking;

/// <summary>
/// A camera that can stay open never starts beside the real sensors, however either was given, so nobody who keeps
/// asking for photos can take the one meant for a person who just moved. Neither alone is refused.
/// </summary>
public sealed class MovementPhotoTests
{
    /// <summary>How long a start or a stop may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>What the refusal says, written out here so its words can't change unseen.</summary>
    private static readonly string Refusal =
        """
        The device service was given a camera that can stay open, together with the real sensors. Until N2.10's step 6g,
        somebody who keeps asking for photos could take the one meant for a person who just moved, so it did not start.
        Set the camera to single photos. For a short try the sensors may be pretend, but then the Eye notices nobody.
        """.ReplaceLineEndings(" ");

    /// <summary>Each way such a camera and sensors that aren't the pretend ones come together.</summary>
    private static readonly Dictionary<string, Func<Board, DeviceHostBuilder>> OpenPairs = new()
    {
        ["the driver as fitted"] = board => board.WithRealSensors()
            .WithCamera(inputs => new CameraDriver(inputs.Hardware, inputs.BuildWatch(inputs.Hardware.OwnHeat!),
                inputs.Journal, inputs.Time))
            .WithCameraHardware(() => board.OpenHardware),
        ["a handed-in driver"] = board => board.WithRealSensors().WithCamera(board.MakeOpenDriver()),
        ["a later camera in place of single stills"] = board => board.WithRealSensors()
            .WithCamera(inputs => new CameraDriver(inputs.Hardware,
                inputs.BuildWatch(new CameraHeat(HeatLimits.Highest, inputs.Time)), inputs.Journal, inputs.Time))
            .WithCameraHardware(() => board.Stills)
            .WithCamera(board.MakeOpenDriver()),
        ["an unknown camera"] = board => board.WithRealSensors().WithCamera(board.Unknown),
        ["unknown sensors"] = board => board.WithPretendParts()
            .WithCamera(board.MakeOpenDriver())
            .WithPresenceSensor(new CountedPresence())
    };

    private Board _board = null!;

    /// <summary>The names of those ways, each a case of its own.</summary>
    private static IEnumerable<string> PairNames => OpenPairs.Keys;

    /// <summary>Fresh pretend hardware for each test.</summary>
    [SetUp]
    public void SetUp() => _board = new Board();

    /// <summary>The hardware goes with the test, once its asserts have read it.</summary>
    [TearDown]
    public void TearDown() => _board.Dispose();

    /// <summary>
    /// The start is refused in those words alone, and before it touched anything: no photo, no pin and no port.
    /// </summary>
    [TestCaseSource(nameof(PairNames))]
    public async Task RealSensors_BesideACameraThatCanStayOpen_StopTheStart(string pair)
    {
        var refusal = await RefusalOfAStartAsync(OpenPairs[pair](_board));

        Assert.Multiple(() =>
        {
            Assert.That((refusal as OptionsValidationException)?.Failures.Select(said => said.ReplaceLineEndings(" ")),
                Is.EqualTo(new[] { Refusal }), $"what the start said: {refusal}");
            Assert.That(_board.PhotosTaken, Is.Zero, "photos taken");
            Assert.That(_board.PinReads, Is.Zero, "reads of a pin");
            Assert.That(_board.RadarPort.Tries, Is.Zero, "openings of the radar's port");
        });
    }

    /// <summary>
    /// Beside the refusals: the program's own real camera, which takes single stills, passes beside the real sensors.
    /// It is only built, never started.
    /// </summary>
    [Test]
    public async Task RealSensors_BesideACameraOfSingleStills_Pass()
    {
        string[] arguments = CompleteCamera.Arguments(
            ["--Composition:Camera=Real", FixedEye.NoHead, "--Composition:Presence=Real"]);
        var builder = _board.OnItsPins(CameraComposition.Compose(arguments, new PretendEventFlow()));
        await using var service = CompositionTests.Built(builder, out _);

        Assert.Multiple(() =>
        {
            Assert.That(() => service.Services.GetRequiredService<IOptions<ControllerOptions>>().Value, Throws.Nothing);
            Assert.That(service.Services.GetRequiredService<ICamera>(), Is.InstanceOf<CameraDriver>());
            Assert.That(service.Services.GetRequiredService<ICameraHardware>(), Is.InstanceOf<RpicamCameraHardware>());
            Assert.That(service.Services.GetRequiredService<IPresenceSensor>(), Is.InstanceOf<PresenceSensorDriver>());
        });
    }

    /// <summary>
    /// Beside the refusals too: with the pretend sensors, which notice nobody, a camera that can stay open passes.
    /// </summary>
    [Test]
    public async Task PretendSensors_BesideACameraThatCanStayOpen_Pass()
    {
        await using var service =
            CompositionTests.Built(_board.WithPretendParts().WithCamera(_board.MakeOpenDriver()), out _);

        Assert.That(() => service.Services.GetRequiredService<IOptions<ControllerOptions>>().Value, Throws.Nothing);
    }

    /// <summary>
    /// What stopped this service from being built or started, or nothing when it started and then stopped clean.
    /// </summary>
    private static async Task<Exception?> RefusalOfAStartAsync(DeviceHostBuilder builder)
    {
        try
        {
            await using var service = builder.WithWebHost(web => web.UseTestServer()).Build();
            InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
            var started = service.Services.GetRequiredService<StartupSignal>()
                .WaitUntilOpenAsync(CancellationToken.None);

            // A refused start ends the run by itself; one that opens is asked to stop, so nothing outlives the test.
            var running = service.RunAsync();
            await Task.WhenAny(started, running).WaitAsync(Patience);
            service.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
            await running.WaitAsync(Patience);
            return null;
        }
        catch (Exception refused)
        {
            return refused;
        }
    }

    /// <summary>
    /// A board with nothing real on it: a camera that can stay open, its single stills, the sensors' pins and the
    /// radar's port, each counting what was asked of it.
    /// </summary>
    private sealed class Board : IDisposable
    {
        private static readonly PresenceWiringOptions Wiring = new();

        private readonly PretendSensorLines _lines = new();
        private readonly PretendCameraFeedPort _feeds = new(TimeProvider.System);

        /// <summary>The single stills, and the camera that can stay open over them.</summary>
        public Board()
        {
            var heat = new CameraHeat(HeatLimits.Highest, TimeProvider.System);
            OpenHardware = new FedCameraHardware(_feeds, Stills, heat, FeedLimits.Provisional, TimeProvider.System);
        }

        /// <summary>The camera's single stills.</summary>
        public PretendCameraHardware Stills { get; } = new();

        /// <summary>The camera that can stay open.</summary>
        public FedCameraHardware OpenHardware { get; }

        /// <summary>A camera that doesn't say whether it can.</summary>
        public UnknownCamera Unknown { get; } = new();

        /// <summary>The radar's serial port.</summary>
        public PretendRadarPort RadarPort { get; } = new();

        /// <summary>How many photos the camera took, an opening counted as one.</summary>
        public int PhotosTaken => Stills.StillsStarted + (_feeds.OpenedAsync(1).IsCompleted ? 1 : 0);

        /// <summary>How often a sensor's pin was read, which is what opens it.</summary>
        public int PinReads => _lines.Line(Wiring.HeatSensorPin).Reads + _lines.Line(Wiring.RadarOutPin).Reads;

        /// <summary>The real driver over the camera that can stay open, made by hand.</summary>
        public CameraDriver MakeOpenDriver() =>
            new(OpenHardware, QuietWatch.BuildOver(OpenHardware.OwnHeat),
                new CameraLog(NullLogger<CameraLog>.Instance), TimeProvider.System);

        /// <summary>
        /// A complete device of pretend parts without motors, as every camera that can stay open is, on this board's
        /// pins and port.
        /// </summary>
        public DeviceHostBuilder WithPretendParts() =>
            OnItsPins(CompleteCamera.Create(PretendCamera.WithoutMotors()));

        /// <summary>The same with the real driver of the sensors.</summary>
        public DeviceHostBuilder WithRealSensors() =>
            WithPretendParts().WithPresenceSensor(inputs => new PresenceSensorDriver(inputs.HeatSensorLine,
                inputs.RadarOutLine, inputs.RadarPort, PresenceLimits.Provisional, inputs.Journal, inputs.Time));

        /// <summary>This builder, with this board's pins and port in place of a real board's.</summary>
        public DeviceHostBuilder OnItsPins(DeviceHostBuilder builder) =>
            builder.WithPresenceLines(() => _lines).WithRadarPort(_ => RadarPort);

        /// <summary>Lets the pins go.</summary>
        public void Dispose() => _lines.Dispose();
    }

    /// <summary>The pretend camera behind a camera nobody knows, which says nothing of staying open.</summary>
    private sealed class UnknownCamera : ICamera
    {
        private readonly PretendCamera _camera = PretendCamera.WithoutMotors();

        /// <inheritdoc />
        public AimAngles Aim => _camera.Aim;

        /// <inheritdoc />
        public AimReach Reach => _camera.Reach;

        /// <inheritdoc />
        public PictureLimits Limits => _camera.Limits;

        /// <inheritdoc />
        public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken) =>
            _camera.AimAtAsync(aim, cancellationToken);

        /// <inheritdoc />
        public Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken) =>
            _camera.CaptureAsync(request, cancellationToken);

        /// <inheritdoc />
        public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken) =>
            _camera.ReadSceneLightAsync(cancellationToken);

        /// <inheritdoc />
        public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
            _camera.CheckHealthAsync(cancellationToken);
    }
}
