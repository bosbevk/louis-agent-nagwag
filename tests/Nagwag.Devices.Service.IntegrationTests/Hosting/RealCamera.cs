using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;

namespace Nagwag.Devices.Service.IntegrationTests.Hosting;

/// <summary>
/// A camera service for a test that binds real sockets: the test's camera and pretend parts for the rest, in an area
/// its settings name, with the two loopback addresses the program must listen on.
/// </summary>
internal static class RealCamera
{
    /// <summary>The two addresses the program binds, and the only ones it may.</summary>
    public static readonly string[] LoopbackAddresses = ["http://127.0.0.1:5100", "http://[::1]:5100"];

    /// <summary>The area the camera watches, since the settings' own is empty and a camera needs one.</summary>
    private const string AreaArgument = "--Device:Area=front-yard";

    /// <summary>A builder for the camera's profile with this camera, the pretend parts, and these arguments.</summary>
    public static DeviceServiceBuilder Create(ICamera camera, params string[] args) =>
        DeviceServiceBuilder.Create(DeviceProfile.Camera, [AreaArgument, .. args])
            .WithCamera(camera)
            .WithPresenceSensor(new PretendPresenceSensor())
            .WithThermalSensor(new PretendThermalSensor())
            .WithSpeaker(new PretendSpeaker())
            .WithEventFlow(new PretendEventFlow());
}
