using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Messages.Start;

namespace Nagwag.Devices.Service.Hosting.Fitting.Checking;

/// <summary>
/// Refuses a start with a camera that can stay open beside the real sensors: such a camera may be slowed while it is
/// warm, and somebody who keeps asking could then take the photo meant for a person who just moved. No setting switches
/// it off.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class MovementPhotoValidator(ICamera camera, IPresenceSensor presence)
    : IValidateOptions<ControllerOptions>
{
    /// <summary>Passes pretend sensors beside any camera, and any sensors beside a camera of single photos.</summary>
    public ValidateOptionsResult Validate(string? name, ControllerOptions options)
    {
        // The very parts the service runs on are asked, never a setting. Sensors nobody knows count as real, and a
        // camera that doesn't say counts as one that can stay open.
        if (presence is PretendPresenceSensor || !camera.MayKeepItsModuleOpen)
            return ValidateOptionsResult.Success;

        return ValidateOptionsResult.Fail(MessageText.Template(DeviceServiceStartMessage.OpenCameraBesideRealSensors));
    }
}
