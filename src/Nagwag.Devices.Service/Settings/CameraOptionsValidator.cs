using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Messages.Settings.Holes;

namespace Nagwag.Devices.Service.Settings;

/// <summary>
/// Checks the camera's settings as the service starts. Each axis's range must run from a lower angle to a higher one,
/// keep its home angle, and, on an axis that turns, stay within what the camera can move, so the settings may narrow
/// the camera's reach, never widen it; and each deadline must be a wait the device's clock can make.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class CameraOptionsValidator(ICamera camera) : IValidateOptions<CameraOptions>
{
    /// <summary>Passes settings that each keep these rules, and says why the first that doesn't fails.</summary>
    public ValidateOptionsResult Validate(string? name, CameraOptions options)
    {
        var refusal = RefusalOf(AimAxis.Pan, options.Pan)
                      ?? RefusalOf(AimAxis.Tilt, options.Tilt)
                      ?? RefusalOf(CameraOptions.CaptureDeadlineKey, options.CaptureDeadline)
                      ?? RefusalOf(CameraOptions.AimDeadlineKey, options.AimDeadline);
        return refusal is null ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(refusal);
    }

    /// <summary>Why a deadline from the settings is refused, or nothing when the clock can make it.</summary>
    private static string? RefusalOf(string key, TimeSpan deadline)
    {
        if (WaitLimits.Allows(deadline))
            return null;

        var outside = new CameraDeadlineOutsideLimitsHoles(key, deadline, WaitLimits.Shortest, WaitLimits.Longest);
        return MessageText.Format(SettingsMessage.CameraDeadlineOutsideLimits, outside);
    }

    /// <summary>Why one axis's range from the settings is refused, or nothing when it may be kept.</summary>
    private string? RefusalOf(AimAxis axis, AngleRangeOptions set)
    {
        var (minKey, maxKey) = CameraOptions.KeysOf(axis);

        if (set.MinDegrees >= set.MaxDegrees)
        {
            var backwards = new CameraRangeBackwardsHoles(axis.Wire(), minKey, set.MinDegrees, maxKey, set.MaxDegrees);
            return MessageText.Format(SettingsMessage.CameraRangeBackwards, backwards);
        }

        // 0 is the home angle the camera was calibrated to and returns to, so a range must keep it.
        if (!set.ToRange().Allows(0))
        {
            var withoutHome = new CameraRangeWithoutHomeHoles(axis.Wire(), minKey, set.MinDegrees, maxKey,
                set.MaxDegrees);
            return MessageText.Format(SettingsMessage.CameraRangeWithoutHome, withoutHome);
        }

        // An axis that can't turn has nothing to narrow, so any sound range passes: in force it is the reach alone.
        var reach = camera.Reach.For(axis);
        if (reach.IsFixed)
            return null;

        // The camera's reach is its own, in code, so the settings can only choose a range inside it.
        if (reach.Allows(set.MinDegrees) && reach.Allows(set.MaxDegrees))
            return null;

        var beyond = new CameraRangeBeyondReachHoles(axis.Wire(), minKey, set.MinDegrees, maxKey, set.MaxDegrees,
            reach.MinDegrees, reach.MaxDegrees);
        return MessageText.Format(SettingsMessage.CameraRangeBeyondReach, beyond);
    }
}
