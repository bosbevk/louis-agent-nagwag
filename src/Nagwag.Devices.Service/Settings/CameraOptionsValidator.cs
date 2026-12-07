using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Messages.Settings.Holes;

namespace Nagwag.Devices.Service.Settings;

/// <summary>
/// Checks the camera's range from its settings as the service starts: it must run left to right, keep straight ahead,
/// and stay within what the camera can turn, so the settings may narrow the camera's reach, never widen it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class CameraOptionsValidator(ICamera camera) : IValidateOptions<CameraOptions>
{
    /// <summary>
    /// Passes a range that runs left to right within the camera's reach, and says why any other fails.
    /// </summary>
    public ValidateOptionsResult Validate(string? name, CameraOptions options)
    {
        if (options.MinDegrees >= options.MaxDegrees)
        {
            var backwards = new CameraRangeBackwardsHoles(options.MinDegrees, options.MaxDegrees);
            var refusal = MessageText.Format(SettingsMessage.CameraRangeBackwards, backwards);
            return ValidateOptionsResult.Fail(refusal);
        }

        // 0 is the straight ahead the camera was calibrated to and returns to, so a range must keep it.
        if (!new PanLimits(options.MinDegrees, options.MaxDegrees).Allows(0))
        {
            var withoutZero = new CameraRangeWithoutStraightAheadHoles(options.MinDegrees, options.MaxDegrees);
            var refusal = MessageText.Format(SettingsMessage.CameraRangeWithoutStraightAhead, withoutZero);
            return ValidateOptionsResult.Fail(refusal);
        }

        // The camera's reach is its own, in code, so the settings can only choose a range inside it.
        var reach = camera.Reach;
        if (reach.Allows(options.MinDegrees) && reach.Allows(options.MaxDegrees))
            return ValidateOptionsResult.Success;

        var beyond = new CameraRangeBeyondReachHoles(
            options.MinDegrees, options.MaxDegrees, reach.MinDegrees, reach.MaxDegrees);
        var tooWide = MessageText.Format(SettingsMessage.CameraRangeBeyondReach, beyond);
        return ValidateOptionsResult.Fail(tooWide);
    }
}
