using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Fitting.Opening;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Hosting.Composition;
using Nagwag.Devices.Service.Tests.Hosting.WithoutMotors;

namespace Nagwag.Devices.Service.Tests.Hosting.Fitting.Opening;

/// <summary>
/// The real camera is made to be kept open only when its setting says so. Without it the Eye is put together just as
/// before, and with it the start says so, the sensors must be pretend, and only the camera gets the longer deadline.
/// </summary>
[NonParallelizable]
public sealed class KeptOpenCameraTests
{
    /// <summary>The setting that lets the camera be kept open, on the start line.</summary>
    internal const string KeptOpen = "--CameraFeed:KeepOpen=True";

    /// <summary>What the start says of it, written out so its words can't change unseen.</summary>
    private const string Said =
        "CameraFeed:KeepOpen is on: the camera can be kept open, so its program may go on running between photos.";

    /// <summary>
    /// Without the setting, or with it off, the camera takes single photos alone and neither the open camera nor its
    /// port is ever made. Its trials keep a photo's 10 s, and its start every driver's.
    /// </summary>
    [TestCase]
    [TestCase("--CameraFeed:KeepOpen=False")]
    public async Task WithoutTheSetting_TheCameraTakesSinglePhotosAlone(params string[] args)
    {
        await using var service = CompositionTests.Built(RealCamera(args), out _);

        var hardware = service.Services.GetRequiredService<ICameraHardware>();
        Assert.Multiple(() =>
        {
            Assert.That(hardware, Is.InstanceOf<RpicamCameraHardware>());
            Assert.That(service.Services.GetRequiredService<ICamera>().MayKeepItsModuleOpen, Is.False);
            Assert.That(FittedFeed.ProofDeadlineIn(service.Services), Is.Null);
            Assert.That(FittedFeed.TrialDeadlineIn(service.Services).Longest, Is.EqualTo(TimeSpan.FromSeconds(10)));
        });
    }

    /// <summary>
    /// With it, the same driver runs over a camera that can stay open, made without starting anything, and both a start
    /// and a trial get its 20 seconds while every other driver keeps the start's own 17.
    /// </summary>
    [Test]
    public async Task WithTheSetting_TheCameraCanStayOpen_AndHasItsOwnDeadline()
    {
        await using var service = CompositionTests.Built(RealCamera(KeptOpen), out _);
        var services = service.Services;

        var twenty = TimeSpan.FromSeconds(20);
        Assert.Multiple(() =>
        {
            Assert.That(services.GetRequiredService<ICamera>(), Is.InstanceOf<CameraDriver>());
            Assert.That(services.GetRequiredService<ICamera>().MayKeepItsModuleOpen, Is.True);
            Assert.That(services.GetRequiredService<ICameraHardware>(), Is.InstanceOf<FedCameraHardware>());
            Assert.That(FittedFeed.ProofDeadlineIn(services), Is.EqualTo(twenty));
            Assert.That(FittedFeed.TrialDeadlineIn(services).Longest, Is.EqualTo(twenty));
            Assert.That(services.GetRequiredService<IOptions<QualificationOptions>>().Value.Deadline,
                Is.EqualTo(TimeSpan.FromSeconds(17)));
        });
    }

    /// <summary>
    /// A service that is let go lets its open camera's port go too, so no program can be started after it.
    /// </summary>
    [Test]
    public async Task AServiceLetGo_LetsThePortGo()
    {
        var service = CompositionTests.Built(RealCamera(KeptOpen), out _);
        var port = service.Services.GetRequiredService<RpicamFeedPort>();
        service.Services.GetRequiredService<ICamera>();

        await service.DisposeAsync();

        await Assert.ThatAsync(() => port.OpenAsync(CancellationToken.None), Throws.TypeOf<ObjectDisposedException>());
    }

    /// <summary>The setting beside the real sensors is refused, and nothing is started.</summary>
    [Test]
    public async Task WithTheSetting_BesideTheRealSensors_TheStartIsRefused()
    {
        using var lines = new PretendSensorLines();
        var builder = RealCamera(KeptOpen, "--Composition:Presence=Real")
            .WithPresenceLines(_ => lines)
            .WithRadarPort(_ => new PretendRadarPort());
        await using var service = CompositionTests.Built(builder, out _);

        Assert.That(() => service.Services.GetRequiredService<IOptions<ControllerOptions>>().Value,
            Throws.TypeOf<OptionsValidationException>().With.Message
                .Contains("a camera that can stay open, together with the real sensors"));
    }

    /// <summary>
    /// The start says once that the camera can be kept open, proves it by opening it once, closes it again, and stops
    /// clean.
    /// </summary>
    [Test]
    public async Task ACameraThatCanStayOpen_IsSaidOnce_AndProvedByOneOpening()
    {
        using var logs = new RecordingLogs();
        var feeds = new PretendCameraFeedPort(TimeProvider.System);
        var stills = new PretendCameraHardware();
        var heat = new CameraHeat(HeatLimits.Highest, TimeProvider.System);
        var open = new FedCameraHardware(feeds, stills, heat, FeedLimits.Provisional, TimeProvider.System);
        await using var service = CompositionTests.Built(LoggedTo(logs, RealCamera().WithCameraHardware(() => open)),
            out _);

        var thrown = await RealPresenceTests.RunThenStopAsync(service, () => Task.CompletedTask);

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(Lines(logs), Is.EqualTo(new[] { Said }));
            Assert.That(feeds.OpenedAsync(1).IsCompleted, Is.True, "it was opened");
            Assert.That(stills.StillsStarted, Is.Zero, "single photos beside it");
            Assert.That(open.HoldsAChild, Is.False);
        });
    }

    /// <summary>A camera of single photos says nothing of it.</summary>
    [Test]
    public async Task ACameraOfSinglePhotos_SaysNothingOfIt()
    {
        using var logs = new RecordingLogs();
        var stills = new PretendCameraHardware();
        await using var service = CompositionTests.Built(LoggedTo(logs, RealCamera().WithCameraHardware(() => stills)),
            out _);

        await RealPresenceTests.RunThenStopAsync(service, () => Task.CompletedTask);

        Assert.That(Lines(logs), Is.Empty);
    }

    /// <summary>The lines that name the open camera's settings, but for the list of the changed ones.</summary>
    private static IEnumerable<string> Lines(RecordingLogs logs) =>
        logs.Entries.Where(entry => entry.Category == typeof(DeviceHost).FullName && entry.Text.Contains("CameraFeed"))
            .Select(entry => entry.Text.ReplaceLineEndings(" "));

    /// <summary>This builder, with its log kept here.</summary>
    private static DeviceHostBuilder LoggedTo(RecordingLogs logs, DeviceHostBuilder builder) =>
        builder.WithWebHost(web => web.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(logs)));

    /// <summary>The program's own composition of the real camera, with these arguments.</summary>
    internal static DeviceHostBuilder RealCamera(params string[] args) =>
        CameraComposition.Compose(
            CompleteCamera.Arguments(["--Composition:Camera=Real", FixedEye.NoHead, .. args]), new PretendEventFlow());
}
