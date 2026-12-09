using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Health;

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
    public static DeviceServiceBuilder Compose(string[] args, IEventFlow flow) =>
        DeviceServiceBuilder.Create(DeviceProfile.Camera, args)
            .WithCamera(new PretendCamera())
            .WithPresenceSensor(new PretendPresenceSensor())
            .WithThermalSensor(new PretendThermalSensor())
            .WithSpeaker(new PretendSpeaker())
            .WithInfraredLights(inputs =>
                new InfraredLightsDriver(new PretendLightsHardware(), inputs.History, inputs.Journal, inputs.Time))
            .WithEventFlow(flow);
}
