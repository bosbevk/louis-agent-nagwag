using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Watch;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Camera.Heat;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Tests.Camera.Cooling;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Hosting.Fitting;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.Hosting.Stopping;

/// <summary>
/// The service's stop over the real camera's driver and the pretend camera hardware: a still in flight is called off
/// and gone before the run ends, and one whose child won't go fails the run, so a camera is never left held unseen.
/// </summary>
[NonParallelizable]
public sealed class RealCameraStopTests
{
    /// <summary>How long real time is given for a still or a run the test has already decided to end.</summary>
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    private PretendCameraHardware _hardware = null!;
    private CameraDriver _driver = null!;

    /// <summary>A fresh driver over fresh pretend hardware.</summary>
    [SetUp]
    public void SetUp()
    {
        _hardware = new PretendCameraHardware();
        var watch = QuietWatch.BuildBesideACoolPi(TimeProvider.System);
        _driver = new CameraDriver(_hardware, watch, new CameraLog(NullLogger<CameraLog>.Instance),
            TimeProvider.System);
    }

    /// <summary>
    /// The service's stop calls off a still in flight and ends clean, and the camera is locked out by it.
    /// </summary>
    [Test]
    public async Task AStillInFlight_IsCalledOff_ByTheServicesStop()
    {
        await using var service = Built();
        Task still = Task.CompletedTask;
        HeldCapture? held = null;

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            held = _hardware.Hold();
            still = _driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
            await held.Reached.WaitAsync(Wait);
        });
        var endedWithTheRun = still.IsCompleted;
        held?.Release();

        Assert.Multiple(() =>
        {
            Assert.That(endedWithTheRun, Is.True, "the still outlived the run");
            Assert.That(async () => await still.WaitAsync(Wait), Throws.InstanceOf<OperationCanceledException>());
            Assert.That(thrown, Is.Null);
            Assert.That(ModulesReason(), Is.EqualTo(PartReason.ProtectionLockout));
        });
    }

    /// <summary>
    /// A still whose child won't go is walked away from at the stop's deadline, the run fails, and the module says why.
    /// </summary>
    [Test]
    public async Task AStillThatWontGo_FailsTheRun_WithTheModuleDown()
    {
        await using var service = Built("--OrderlyStop:Deadline=00:00:00.200");
        Task still = Task.CompletedTask;
        HeldCapture? held = null;

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            held = _hardware.HoldPastItsCallOff();
            still = _driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
            await held.Reached.WaitAsync(Wait);
        });

        // The service and the driver give up at the same deadline, so the driver may mark its module just after.
        await ControllerRig.UntilAsync(() => ModulesReason() == PartReason.CannotClose, "The module's fault");
        held?.Release();
        await Task.WhenAny(still, Task.Delay(Wait));

        Assert.That(thrown, Is.InstanceOf<OrderlyStopFailedException>());
    }

    /// <summary>
    /// The longest a stop can take, with the deadline the code has by itself. The photo under way is gone after 9
    /// seconds, and in that moment the watch's last round begins and its read of the Pi hangs for 2 more. The stop ends
    /// at 11 seconds, with nothing failed.
    /// </summary>
    [Test]
    public async Task APhotoAndTheWatchsLastRead_AsLateAsTheyMayBe_EndInTime()
    {
        // The rounds come every 10 seconds, so a stop at 1 second has its photo gone just as one begins.
        var clock = new DeadlineClock(DateTimeOffset.UnixEpoch);
        var (pi, watchsBound) = (new PretendPiThermometer(), TimeSpan.FromSeconds(2));
        var watch = new HeatWatch(new CameraHeat(HeatLimits.Highest, clock), new PiTemperatureReader(pi, clock),
            new PretendCameraPower(), clock);
        _driver = new CameraDriver(_hardware, watch, new CameraLog(NullLogger<CameraLog>.Instance), clock);
        using var frames = new FrameStore(FrameLimits.Default, clock);
        var stop = await StopOfAStartedCameraAsync(clock, frames);
        clock.Advance(TimeSpan.FromSeconds(1));
        var held = _hardware.HoldPastItsCallOff();
        var photo = _driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        await held.Reached.WaitAsync(Wait);
        var lastRead = pi.HangRead();
        int boundsBefore = clock.CountSet(watchsBound);

        var stopping = stop.RunAsync();
        clock.Advance(TimeSpan.FromSeconds(9));
        await ControllerRig.UntilAsync(() => lastRead.Reached.IsCompleted, "The watch's last read");
        held.Fail(CameraCause.TimedOut);

        // The round's two reads each have their 2 seconds, and so has the stop's wait for that round.
        await ControllerRig.UntilAsync(() => clock.CountSet(watchsBound) >= boundsBefore + 3, "The end of the watch");
        clock.Advance(watchsBound - TimeSpan.FromTicks(1));
        await Task.WhenAny(stopping, Task.Delay(TimeSpan.FromMilliseconds(200)));
        bool waits = !stopping.IsCompleted;
        clock.Advance(TimeSpan.FromTicks(1));
        var failures = await stopping.WaitAsync(Wait);
        lastRead.LetGo();
        await Task.WhenAny(photo, Task.Delay(Wait));

        Assert.Multiple(() =>
        {
            Assert.That(waits, Is.True, "the stop was over before the watch's last read was");
            Assert.That(failures, Is.Empty);
            Assert.That(photo.Exception?.InnerException, Is.InstanceOf<PartFailedException>());
        });
    }

    /// <summary>
    /// The device's own stop with the deadlines the code has by itself, put together by hand once the start has
    /// qualified the driver.
    /// </summary>
    private async Task<OrderlyStop> StopOfAStartedCameraAsync(TimeProvider clock, FrameStore frames)
    {
        HealthRegister.Source[] sources =
        [
            new(_driver, ICamera.FixedParts),
            new(frames, [DevicePart.FrameStore]),
            new(new PretendPresenceSensor(), IPresenceSensor.Parts),
            new(new PretendSpeaker(), [DevicePart.Speaker])
        ];
        var register = new HealthRegister(DeviceProfile.FixedCamera, sources, NullLogger<HealthRegister>.Instance);
        var overdue = new OverdueCalls(clock, NullLogger<OverdueCalls>.Instance);
        var calls = new PartCalls(register, overdue, _driver);
        var inhibit = new LightsInhibit(null, calls, clock);
        var qualification = new StartupQualification([new QualifyingDriver(_driver, ICamera.FixedParts)], calls,
            register, inhibit, Options.Create(new QualificationOptions()), clock,
            NullLogger<StartupQualification>.Instance);
        await qualification.RunAsync(CancellationToken.None).WaitAsync(Wait);
        Assert.That(ModulesReason(), Is.Null, "the start didn't prove the camera");

        return new OrderlyStop(inhibit, null,
            [new StoppingDriver(_driver, ICamera.FixedParts)], qualification, calls, register,
            Options.Create(new OrderlyStopOptions()), clock, NullLogger<OrderlyStop>.Instance);
    }

    /// <summary>A complete camera given the driver as it is, with these arguments, served in memory.</summary>
    private DeviceHost Built(params string[] args)
    {
        var service = CompleteCamera.Create(_driver, args).WithWebHost(web => web.UseTestServer()).Build();
        InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
        return service;
    }

    /// <summary>Why the driver's camera module is down now, or nothing when it is ok.</summary>
    private PartReason? ModulesReason() =>
        _driver.CheckHealthAsync(CancellationToken.None).Result
            .Single(health => health.Part == DevicePart.CameraModule).Reason;
}
