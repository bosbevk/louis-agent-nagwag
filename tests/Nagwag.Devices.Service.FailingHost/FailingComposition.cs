using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;

namespace Nagwag.Devices.Service.FailingHost;

/// <summary>The device this program runs, which its first argument picks by the way it fails.</summary>
internal static class FailingComposition
{
    /// <summary>
    /// The service's own composition on a board's flow that fails. Asked for the stuck sensor, it is a camera put
    /// together by hand around that sensor, since the composition takes none from a program. The sensor is made as a
    /// real driver is, so it writes to the service's own log, and it never touches the board's lines or port.
    /// </summary>
    public static DeviceHostBuilder Compose(string[] args) =>
        args is [StuckSensor.Argument, var signsFile, .. var settings]
            ? DeviceHostBuilder.Create(DeviceProfile.Camera, settings)
                .WithCamera(new PretendCamera())
                .WithPresenceSensor(inputs => new StuckSensor(inputs.Journal, signsFile))
                .WithSpeaker(new PretendSpeaker())
                .WithEventFlow(new PretendEventFlow())
            : CameraComposition.Compose(args, new FailingEventFlow());
}
