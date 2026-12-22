using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Messages.Settings.Holes.Stills;

namespace Nagwag.Devices.Service.Settings.Stills;

/// <summary>
/// Checks the still's settings as the service starts, by the camera's own limits, the ones its driver refuses them by,
/// so a setting outside them stops the start naming its key.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class CameraStillOptionsValidator(RpicamLimits limits) : IValidateOptions<CameraStillOptions>
{
    /// <summary>Passes settings inside the camera's limits, and names the first that isn't.</summary>
    public ValidateOptionsResult Validate(string? name, CameraStillOptions options)
    {
        if (limits.FindSettingOutside(options.ToSettings()) is not { } setting)
            return ValidateOptionsResult.Success;

        var outside = new StillSettingOutsideLimitsHoles(CameraStillOptions.KeyOf(setting));
        return ValidateOptionsResult.Fail(MessageText.Format(SettingsMessage.StillSettingOutsideLimits, outside));
    }
}
