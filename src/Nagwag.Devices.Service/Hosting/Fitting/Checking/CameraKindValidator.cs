using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Hosting.Fitting.Checking;

/// <summary>
/// Holds a device set up without motors to a camera that can't turn, and one set up to turn to a camera that can, as
/// the service starts, so its kind is never a word its hardware goes against.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class CameraKindValidator(DeviceProfile profile, ICamera camera) : IValidateOptions<CameraOptions>
{
    /// <summary>Passes a camera whose reach is the one its kind of device has, whatever the settings say.</summary>
    public ValidateOptionsResult Validate(string? name, CameraOptions options) =>
        (profile.Turns, camera.Reach.IsFixed) switch
        {
            (true, true) => Fail(DeviceServiceStartMessage.FixedCameraWithAHead),
            (false, false) => Fail(DeviceServiceStartMessage.TurningCameraWithoutAHead),
            _ => ValidateOptionsResult.Success
        };

    /// <summary>Stops the start with these words.</summary>
    private static ValidateOptionsResult Fail(DeviceServiceStartMessage why) =>
        ValidateOptionsResult.Fail(MessageText.Template(why));
}
