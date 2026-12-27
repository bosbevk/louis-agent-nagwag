using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Tests.Camera.Cooling;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Hosting.Fitting;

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
        var watch = QuietWatch.BuildOver(new CameraHeat(HeatLimits.Highest, TimeProvider.System));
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
