using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Settings.Feed;

namespace Nagwag.Devices.Service.Hosting.Fitting.Checking;

/// <summary>
/// Refuses a start with a camera that can stay open beside the real sensors: such a camera may be slowed while it is
/// warm, and somebody who keeps asking could then take the photo meant for a person who just moved. Only fast photos,
/// which need those sensors, let the two stand together.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class MovementPhotoValidator(
    ICamera camera, IPresenceSensor presence, IOptions<CameraFeedOptions> feed) : IValidateOptions<ControllerOptions>
{
    /// <summary>
    /// With fast photos of the device's own camera, passes its own sensors alone. Without them, passes pretend sensors
    /// beside any camera, and any sensors beside a camera of single photos.
    /// </summary>
    public ValidateOptionsResult Validate(string? name, ControllerOptions options)
    {
        // The very parts the service runs on are asked, never a setting. The checked settings never have fast photos on
        // without a camera that may be kept open, so both were asked for.
        if (camera is CameraDriver && feed.Value.FastPhotos)
            return presence is PresenceSensorDriver
                ? ValidateOptionsResult.Success
                : Refuse(DeviceServiceStartMessage.FastPhotosWithoutOwnSensors);

        // Sensors nobody knows count as real, and a camera that doesn't say counts as one that can stay open.
        if (presence is PretendPresenceSensor || !camera.MayKeepItsModuleOpen)
            return ValidateOptionsResult.Success;

        return Refuse(DeviceServiceStartMessage.OpenCameraBesideRealSensors);
    }

    /// <summary>The refusal in these words.</summary>
    private static ValidateOptionsResult Refuse(DeviceServiceStartMessage why) =>
        ValidateOptionsResult.Fail(MessageText.Template(why));
}
