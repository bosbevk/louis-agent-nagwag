using Microsoft.Extensions.DependencyInjection.Extensions;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Contract.Thermal;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Camera.Heat;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;

namespace Nagwag.Devices.Service.Tests;

/// <summary>
/// A camera with every part of its profile but the infrared lights: the test's camera, and a pretend presence sensor,
/// thermal sensor and speaker, in an area its settings name. A test that needs the lights fits them itself, and only a
/// test of a missing part builds one with less.
/// </summary>
internal static class CompleteCamera
{
    /// <summary>
    /// The area every test's camera watches, since the settings' own is empty and a camera needs one.
    /// </summary>
    private const string AreaArgument = "--Device:Area=front-yard";

    /// <summary>
    /// The pretend drivers, the pretend head and the bench's picture switch off, named on every test's command line,
    /// which outranks the environment, so a setting a shell on the bench left behind never puts a test's device on the
    /// board's own camera, pins or port, takes its head away, or lets a picture in where a test expects it refused.
    /// </summary>
    private static readonly string[] PretendArguments =
    [
        "--Composition:Camera=Pretend", "--Composition:Presence=Pretend", "--Composition:Head=Pretend",
        "--Bench:PicturesInWatching=False"
    ];

    /// <summary>
    /// A builder for the kind of device this camera makes, with these arguments, given the camera and the other parts.
    /// </summary>
    public static DeviceHostBuilder Create(ICamera camera, params string[] args) =>
        Give(DeviceHostBuilder.Create(ProfileFor(camera), Arguments(args)), camera);

    /// <summary>
    /// The same builder, with these parts and event flow, which the test makes sense someone, fail, and speak for the
    /// brain.
    /// </summary>
    public static DeviceHostBuilder Create(
        ICamera camera, IPresenceSensor presence, IThermalSensor thermal, ISpeaker speaker, IEventFlow flow,
        params string[] args) =>
        Give(DeviceHostBuilder.Create(ProfileFor(camera), Arguments(args)), camera, presence, thermal, speaker,
            flow);

    /// <summary>The kind of device this camera makes: one without motors when it can't turn at all.</summary>
    private static DeviceProfile ProfileFor(ICamera camera) =>
        camera.Reach.IsFixed ? DeviceProfile.FixedCamera : DeviceProfile.Camera;

    /// <summary>
    /// The program's arguments with the test's area, the pretend drivers and the switch first, so an argument of the
    /// test's own that sets any of them wins.
    /// </summary>
    public static string[] Arguments(string[] args) => [AreaArgument, .. PretendArguments, .. args];

    /// <summary>
    /// Gives a builder this camera, a pretend presence sensor, thermal sensor and speaker, and a pretend event flow.
    /// </summary>
    public static DeviceHostBuilder Give(DeviceHostBuilder builder, ICamera camera) =>
        Give(builder, camera, new PretendPresenceSensor(), new PretendThermalSensor(), new PretendSpeaker(),
            new PretendEventFlow());

    /// <summary>
    /// The same builder beside a pretend Pi that is cool, with a pretend switch of the camera's power, so a real
    /// camera's driver isn't slowed on a computer that has neither. What a test gave of its own before this stays.
    /// </summary>
    public static DeviceHostBuilder BesideAPretendPi(DeviceHostBuilder builder) =>
        builder.WithWebHost(web => web.ConfigureServices(services =>
        {
            services.TryAddSingleton<IPiThermometer>(_ => new PretendPiThermometer());
            services.TryAddSingleton<ICameraPower>(_ => new PretendCameraPower());
        }));

    /// <summary>The same parts, with these other parts and event flow.</summary>
    private static DeviceHostBuilder Give(
        DeviceHostBuilder builder, ICamera camera, IPresenceSensor presence, IThermalSensor thermal,
        ISpeaker speaker, IEventFlow flow) =>
        builder
            .WithCamera(camera)
            .WithPresenceSensor(presence)
            .WithThermalSensor(thermal)
            .WithSpeaker(speaker)
            .WithEventFlow(flow);
}
