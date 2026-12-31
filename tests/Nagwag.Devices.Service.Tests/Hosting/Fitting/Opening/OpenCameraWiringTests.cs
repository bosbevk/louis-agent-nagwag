using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Camera.Trials;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Tests.Camera.Feed;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Hosting.Composition;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.Hosting.Fitting.Opening;

/// <summary>
/// What a camera that can stay open needs really reaches the parts that use it: its own deadline at the start and for
/// its trials, both checks of its settings, and one single photos' camera for everybody.
/// </summary>
[NonParallelizable]
public sealed class OpenCameraWiringTests
{
    /// <summary>How long a test waits, in real time, for what must come.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// A camera whose program won't end holds its proof up. The start waits past the 17 seconds every driver has, and
    /// goes on without it at the camera's own 20.
    /// </summary>
    [Test]
    public async Task TheStart_GivesTheCameraItsOwnTwentySeconds()
    {
        var clock = new DeadlineClock(new DateTimeOffset(2026, 12, 24, 21, 0, 0, TimeSpan.Zero));
        var port = new HeldEndFeedPort(clock);
        port.HoldEnds();
        var starting = StartAsync(clock, port);
        var feed = await port.OpenedAsync(1).WaitAsync(Patience);

        // The first picture ends the opening, and from then on only the program's end is waited for.
        clock.Advance(TimeSpan.FromMilliseconds(500));
        await ControllerRig.UntilAsync(() => port.HasDealtWith(1), "The picture that proves the camera");
        feed.GoQuiet();
        clock.Advance(TimeSpan.FromSeconds(19.4));
        await Task.WhenAny(starting, Task.Delay(TimeSpan.FromMilliseconds(200)));
        bool waits = !starting.IsCompleted;
        clock.Advance(TimeSpan.FromSeconds(0.1));
        await using var device = await starting.WaitAsync(Patience);
        var module = device.Services.GetRequiredService<HealthRegister>().Parts
            .Single(health => health.Part == DevicePart.CameraModule);
        port.LetEndsGo();

        Assert.That(waits, Is.True, "it was given up on before its own 20 seconds");
        Assert.That(module.Condition, Is.EqualTo(PartCondition.Unavailable));
    }

    /// <summary>What takes the trials was given the open camera's 20 seconds, and a photo's 10 without it.</summary>
    [TestCase("True", 20)]
    [TestCase("False", 10)]
    public async Task TheTrials_HaveTheDeadlineOfTheirCamera(string keptOpen, int seconds)
    {
        await using var service = CompositionTests.Built(
            KeptOpenCameraTests.RealCamera($"--CameraFeed:KeepOpen={keptOpen}"), out _);

        var trials = service.Services.GetServices<IHostedService>().OfType<CameraTrials>().Single();

        Assert.That(trials.LongestTrial, Is.EqualTo(TimeSpan.FromSeconds(seconds)));
    }

    /// <summary>A deadline too short for an opening is refused by the whole service, naming its key.</summary>
    [Test]
    public void AnOpeningDeadlineTooShort_IsRefusedByTheService()
    {
        var builder = KeptOpenCameraTests.RealCamera(KeptOpenCameraTests.KeptOpen,
            "--CameraFeed:OpeningDeadline=00:00:19");

        // Making the camera reads its settings, so the service can't even be put together.
        Assert.That(() => CompositionTests.Built(builder, out _),
            Throws.TypeOf<OptionsValidationException>().With.Message.Contains("CameraFeed:OpeningDeadline"));
    }

    /// <summary>A stop too short for the open camera's program to end is refused by the whole service.</summary>
    [Test]
    public async Task AStopTooShortForTheEnding_IsRefusedByTheService()
    {
        await using var service = CompositionTests.Built(
            KeptOpenCameraTests.RealCamera(KeptOpenCameraTests.KeptOpen, "--OrderlyStop:Deadline=00:00:07"), out _);

        Assert.That(() => service.Services.GetRequiredService<IOptions<OrderlyStopOptions>>().Value,
            Throws.TypeOf<OptionsValidationException>().With.Message
                .Contains("the program of a camera that is kept open"));
    }

    /// <summary>
    /// The open camera takes its single photos through the service's one camera for those, so a service that was let go
    /// takes none through it either. One of its own would still start a program.
    /// </summary>
    [Test]
    public async Task TheOpenCamera_TakesItsPhotosThroughTheOneCameraThereIs()
    {
        var service = CompositionTests.Built(KeptOpenCameraTests.RealCamera(KeptOpenCameraTests.KeptOpen), out _);
        var camera = service.Services.GetRequiredService<ICameraHardware>();
        Assert.That(camera, Is.InstanceOf<FedCameraHardware>());

        await service.DisposeAsync();

        await Assert.ThatAsync(() => camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None),
            Throws.TypeOf<ObjectDisposedException>());
    }

    /// <summary>
    /// The whole service with the real camera's driver over this port, the rest pretend, on the test's clock.
    /// </summary>
    private static Task<InMemoryDeviceHost> StartAsync(DeadlineClock clock, ICameraFeedPort port)
    {
        var heat = new CameraHeat(HeatLimits.Highest, clock);
        var open = new FedCameraHardware(port, new PretendCameraHardware(), heat, FeedLimits.Provisional, clock);
        return InMemoryDeviceHost.StartAsync(DeviceProfile.FixedCamera, builder => builder
            .WithCamera(inputs =>
                new CameraDriver(inputs.Hardware, inputs.BuildWatch(heat), inputs.Journal, inputs.Time))
            .WithCameraHardware(() => open)
            .WithPresenceSensor(new PretendPresenceSensor())
            .WithThermalSensor(new PretendThermalSensor())
            .WithSpeaker(new PretendSpeaker())
            .WithEventFlow(new PretendEventFlow())
            .WithWebHost(web => web.ConfigureServices(services => services
                .AddSingleton<TimeProvider>(clock)
                .AddSingleton<IPiThermometer>(new PretendPiThermometer()))));
    }
}
