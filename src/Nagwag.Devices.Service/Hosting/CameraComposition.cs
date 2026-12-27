using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Hosting.Composition;
using Nagwag.Devices.Service.Presence;

namespace Nagwag.Devices.Service.Hosting;

/// <summary>
/// The camera's service, put together once: every part it is given, its lights behind their protecting driver, the
/// kind of device, the camera's driver, its head and the presence driver its settings choose, and how the service is
/// built. A program hands it only the board's flow, and then builds and runs what it gets back, adding nothing.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: a host composes through one builder</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public static class CameraComposition
{
    /// <summary>
    /// The parts every composition runs as pretend, beside those whose driver the settings choose and the frame store,
    /// which is the service's own. The lights count, since only the hardware under their driver is pretend, and so does
    /// the board's link, since the builder refuses any real driver beside a flow that isn't the pretend one.
    /// </summary>
    private static readonly DevicePart[] AlwaysPretend =
        [DevicePart.ThermalSensor, DevicePart.Speaker, DevicePart.InfraredLights, DevicePart.BoardLink];

    /// <summary>The camera's service builder, with these arguments, its parts and this board's flow.</summary>
    public static DeviceHostBuilder Compose(string[] args, IEventFlow flow) =>
        Compose(args, flow, new PretendLightsHardware());

    /// <summary>
    /// The same composition over the lights' hardware given; only the service's tests may give their own, so a program
    /// always composes the pretend lights.
    /// </summary>
    internal static DeviceHostBuilder Compose(string[] args, IEventFlow flow, ILightsHardware lightsHardware)
    {
        var builder = DeviceHostBuilder.Create(args, out var composition)
            .WithThermalSensor(new PretendThermalSensor())
            .WithSpeaker(new PretendSpeaker())
            .WithInfraredLights(inputs =>
                new InfraredLightsDriver(lightsHardware, inputs.History, inputs.Journal, inputs.Time))
            .WithEventFlow(flow);

        var fitted = new FittedComposition(PretendUnder(composition));
        return FitPresence(FitCamera(builder, composition), composition.Presence).WithComposition(fitted);
    }

    /// <summary>
    /// Fits the camera on the driver chosen, a pretend one on the head chosen. A real driver whose first still fails
    /// leaves its module down, never its twin in its place.
    /// </summary>
    private static DeviceHostBuilder FitCamera(DeviceHostBuilder builder, CompositionOptions composition) =>
        composition.Camera switch
        {
            DriverSource.Pretend => builder.WithCamera(PretendCameraOn(composition.Head)),
            DriverSource.Real => builder.WithCamera(RealCamera),
            _ => throw new ArgumentOutOfRangeException(nameof(composition))
        };

    /// <summary>The pretend camera on this head, or without motors when it has none.</summary>
    private static PretendCamera PretendCameraOn(HeadSource head) =>
        head switch
        {
            HeadSource.Pretend => new PretendCamera(),
            HeadSource.None => PretendCamera.WithoutMotors(),
            _ => throw new ArgumentOutOfRangeException(nameof(head))
        };

    /// <summary>
    /// Fits the radar and the heat sensor on the driver chosen. A real driver that can't start leaves its parts down,
    /// never its twin in their place.
    /// </summary>
    private static DeviceHostBuilder FitPresence(DeviceHostBuilder builder, DriverSource presence) =>
        presence switch
        {
            DriverSource.Pretend => builder.WithPresenceSensor(new PretendPresenceSensor()),
            DriverSource.Real => builder.WithPresenceSensor(RealPresence),
            _ => throw new ArgumentOutOfRangeException(nameof(presence))
        };

    /// <summary>
    /// The parts these choices leave pretend: every one always so, and those of each twin chosen, a camera without
    /// motors having no head to name.
    /// </summary>
    private static IReadOnlyList<DevicePart> PretendUnder(CompositionOptions composition) =>
    [
        .. AlwaysPretend,
        .. composition.Camera == DriverSource.Pretend ? composition.ToProfile().CameraParts : [],
        .. composition.Presence == DriverSource.Pretend ? IPresenceSensor.Parts : []
    ];

    /// <summary>
    /// The real camera's driver, over what it was given, with the watch over the one record of that camera's heat.
    /// </summary>
    private static CameraDriver RealCamera(CameraInputs inputs)
    {
        var heat = new CameraHeat(HeatLimits.Highest, inputs.Time);
        return new CameraDriver(inputs.Hardware, inputs.BuildWatch(heat), inputs.Journal, inputs.Time);
    }

    /// <summary>The real radar and heat sensor's driver, in its provisional limits, over what it was given.</summary>
    private static PresenceSensorDriver RealPresence(PresenceInputs inputs) =>
        new(inputs.HeatSensorLine, inputs.RadarOutLine, inputs.RadarPort, PresenceLimits.Provisional, inputs.Journal,
            inputs.Time);
}
