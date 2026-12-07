using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;

namespace Nagwag.Devices.Service.Tests;

/// <summary>
/// A camera with every part its profile has a driver for: the test's camera, and a pretend presence sensor, thermal
/// sensor and speaker. Only a test of a missing part builds one with less.
/// </summary>
internal static class CompleteCamera
{
    /// <summary>
    /// A builder for the camera's profile, with these arguments, given this camera and the other parts.
    /// </summary>
    public static DeviceServiceBuilder Create(ICamera camera, params string[] args) =>
        Give(DeviceServiceBuilder.Create(DeviceProfile.Camera, args), camera);

    /// <summary>Gives a builder this camera and a pretend presence sensor, thermal sensor and speaker.</summary>
    public static DeviceServiceBuilder Give(DeviceServiceBuilder builder, ICamera camera) =>
        builder
            .WithCamera(camera)
            .WithPresenceSensor(new PretendPresenceSensor())
            .WithThermalSensor(new PretendThermalSensor())
            .WithSpeaker(new PretendSpeaker());
}
