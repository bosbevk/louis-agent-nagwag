using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting.Composition;

namespace Nagwag.Devices.Service.Hosting;

/// <summary>
/// The camera's service, put together once: its profile, every part it is given, its lights behind their protecting
/// driver, and how the service is built. A program hands it only the board's flow, and then builds and runs what it
/// gets back, adding nothing.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: a host composes through one builder</seealso>
public static class CameraComposition
{
    /// <summary>The camera's service builder, with these arguments, its parts and this board's flow.</summary>
    public static DeviceHostBuilder Compose(string[] args, IEventFlow flow) =>
        Compose(args, flow, new PretendLightsHardware());

    /// <summary>
    /// The same composition over the lights' hardware given; only the service's tests may give their own, so a program
    /// always composes the pretend lights.
    /// </summary>
    internal static DeviceHostBuilder Compose(string[] args, IEventFlow flow, ILightsHardware lightsHardware) =>
        DeviceHostBuilder.Create(DeviceProfile.Camera, args)
            .WithCamera(new PretendCamera())
            .WithPresenceSensor(new PretendPresenceSensor())
            .WithThermalSensor(new PretendThermalSensor())
            .WithSpeaker(new PretendSpeaker())
            .WithInfraredLights(inputs =>
                new InfraredLightsDriver(lightsHardware, inputs.History, inputs.Journal, inputs.Time))
            .WithEventFlow(flow)
            .WithComposition(Pretend);

    /// <summary>
    /// Every part this composition runs as pretend: all but the frame store, which is the service's own. The lights
    /// count, since their driver is real but the hardware under it is pretend, and so does the board's link, whose
    /// flow is the pretend one.
    /// </summary>
    private static FittedComposition Pretend { get; } = new(
    [
        DevicePart.CameraModule, DevicePart.HeadPosition, .. IPresenceSensor.Parts, DevicePart.ThermalSensor,
        DevicePart.Speaker, DevicePart.InfraredLights, DevicePart.BoardLink
    ]);
}
