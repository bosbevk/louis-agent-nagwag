using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting.Composition;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Presence;

namespace Nagwag.Devices.Service.Hosting;

/// <summary>
/// The camera's service, put together once: its profile, every part it is given, its lights behind their protecting
/// driver, the presence driver its settings choose, and how the service is built. A program hands it only the board's
/// flow, and then builds and runs what it gets back, adding nothing.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: a host composes through one builder</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public static class CameraComposition
{
    /// <summary>
    /// The parts every composition runs as pretend: all but the presence sensors, whose driver the settings choose,
    /// and the frame store, which is the service's own. The lights count, since their driver is real but the hardware
    /// under it is pretend, and so does the board's link, since real presence is refused on any flow but the pretend
    /// one and the program passes the pretend one.
    /// </summary>
    private static readonly DevicePart[] AlwaysPretend =
    [
        DevicePart.CameraModule, DevicePart.HeadPosition, DevicePart.ThermalSensor, DevicePart.Speaker,
        DevicePart.InfraredLights, DevicePart.BoardLink
    ];

    /// <summary>The camera's service builder, with these arguments, its parts and this board's flow.</summary>
    public static DeviceHostBuilder Compose(string[] args, IEventFlow flow) =>
        Compose(args, flow, new PretendLightsHardware());

    /// <summary>
    /// The same composition over the lights' hardware given; only the service's tests may give their own, so a program
    /// always composes the pretend lights.
    /// </summary>
    internal static DeviceHostBuilder Compose(string[] args, IEventFlow flow, ILightsHardware lightsHardware)
    {
        var builder = DeviceHostBuilder.Create(DeviceProfile.Camera, args)
            .WithCamera(new PretendCamera())
            .WithThermalSensor(new PretendThermalSensor())
            .WithSpeaker(new PretendSpeaker())
            .WithInfraredLights(inputs =>
                new InfraredLightsDriver(lightsHardware, inputs.History, inputs.Journal, inputs.Time))
            .WithEventFlow(flow);

        // The choice is read once, from the very settings the service runs with, so what it composes is what it says;
        // a word or a key the settings don't know stops it here, before anything is built.
        var composition = CompositionOptions.From(builder.Configuration);
        return FitPresence(builder, composition.Presence, flow);
    }

    /// <summary>
    /// Fits the radar and the heat sensor on the driver chosen, with the parts that leaves pretend. A real driver
    /// that can't start leaves its parts down, never its twin in their place.
    /// </summary>
    private static DeviceHostBuilder FitPresence(DeviceHostBuilder builder, DriverSource presence, IEventFlow flow) =>
        presence switch
        {
            // The real presence driver runs only beside the pretend flow, so a radar whose own settings went unchecked
            // can never keep a house asleep.
            DriverSource.Real when flow is not PretendEventFlow => throw new InvalidOperationException(
                MessageText.Template(DeviceServiceStartMessage.RealPresenceWithoutPretendFlow)),
            DriverSource.Pretend => builder.WithPresenceSensor(new PretendPresenceSensor())
                .WithComposition(new FittedComposition([.. AlwaysPretend, .. IPresenceSensor.Parts])),
            DriverSource.Real => builder.WithPresenceSensor(RealPresence)
                .WithComposition(new FittedComposition(AlwaysPretend)),
            _ => throw new ArgumentOutOfRangeException(nameof(presence))
        };

    /// <summary>The real radar and heat sensor's driver, in its provisional limits, over what it was given.</summary>
    private static PresenceSensorDriver RealPresence(PresenceInputs inputs) =>
        new(inputs.HeatSensorLine, inputs.RadarOutLine, inputs.RadarPort, PresenceLimits.Provisional, inputs.Journal,
            inputs.Time);
}
