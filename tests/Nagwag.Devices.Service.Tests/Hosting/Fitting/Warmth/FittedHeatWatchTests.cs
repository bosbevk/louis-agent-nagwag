using Microsoft.Extensions.DependencyInjection;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Drivers.Board.Heat.Hardware.Sysfs;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware.Power;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Camera.Heat;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Hosting.Composition;
using Nagwag.Devices.Service.Tests.Hosting.WithoutMotors;

namespace Nagwag.Devices.Service.Tests.Hosting.Fitting.Warmth;

/// <summary>
/// The real camera's heat is watched with the device's own thermometer, the very one its health page asks, and with
/// the kernel's word on the camera's power. A test can give its own in place of either.
/// </summary>
public sealed class FittedHeatWatchTests
{
    /// <summary>
    /// Nobody asks the device how warm it is, and its one reader has read the Pi's chip all the same, for the watch.
    /// The camera's power was looked at too.
    /// </summary>
    [Test]
    public async Task TheWatch_AsksTheDevicesOneReader()
    {
        var pi = new PretendPiThermometer();
        var power = new PretendCameraPower();
        var builder = RealCamera().WithWebHost(web => web.ConfigureServices(services =>
            services.AddSingleton<IPiThermometer>(pi).AddSingleton<ICameraPower>(power)));
        await using var service = CompositionTests.Built(builder, out _);
        var reader = service.Services.GetRequiredService<PiTemperatureReader>();

        var thrown = await RealPresenceTests.RunThenStopAsync(service, () =>
            ControllerRig.UntilAsync(() => pi.AnsweredReads > 0 && power.StartedReads > 0, "The watch's round"));

        Assert.That(thrown, Is.Null);
        Assert.That(reader.StartedReads, Is.EqualTo(pi.StartedReads), "the device's reads of its thermometer");
    }

    /// <summary>
    /// With nothing given in their place, both are the kernel's own files. It is only built, never started.
    /// </summary>
    [Test]
    public async Task WithNothingGiven_BothAreTheKernelsFiles()
    {
        await using var service = CompositionTests.BuiltOnThisComputer(RealCamera(), out _);

        Assert.Multiple(() =>
        {
            Assert.That(service.Services.GetRequiredService<IPiThermometer>(), Is.TypeOf<SysfsPiThermometer>());
            Assert.That(service.Services.GetRequiredService<ICameraPower>(), Is.TypeOf<SysfsCameraPower>());
        });
    }

    /// <summary>The program's own composition of the real camera, over pretend hardware.</summary>
    private static DeviceHostBuilder RealCamera() =>
        CameraComposition
            .Compose(CompleteCamera.Arguments(["--Composition:Camera=Real", FixedEye.NoHead]), new PretendEventFlow())
            .WithCameraHardware(() => new PretendCameraHardware());
}
