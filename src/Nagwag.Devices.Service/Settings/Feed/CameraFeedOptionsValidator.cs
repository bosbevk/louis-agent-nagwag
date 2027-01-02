using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Messages.Settings.Holes;
using Nagwag.Devices.Service.Messages.Settings.Holes.Feed;
using Nagwag.Devices.Service.Settings.Stills;

namespace Nagwag.Devices.Service.Settings.Feed;

/// <summary>
/// Checks the open camera's settings as the service starts, by the limits its driver refuses them by. A photo's size it
/// can't take is refused only when the camera is to be kept open.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class CameraFeedOptionsValidator(IOptions<CameraStillOptions> still) : IValidateOptions<CameraFeedOptions>
{
    /// <summary>Passes settings the open camera can take, and names the first it can't.</summary>
    public ValidateOptionsResult Validate(string? name, CameraFeedOptions options)
    {
        if (options is { FastPhotos: true, KeepOpen: false })
            return ValidateOptionsResult.Fail(MessageText.Template(SettingsMessage.FastPhotosWithoutKeepOpen));
        if (options is { AlwaysOn: true, FastPhotos: false })
            return ValidateOptionsResult.Fail(MessageText.Template(SettingsMessage.AlwaysOnWithoutFastPhotos));

        if (!WaitLimits.Allows(options.OpeningDeadline))
        {
            var deadline = new CameraDeadlineOutsideLimitsHoles(CameraFeedOptions.OpeningDeadlineKey,
                options.OpeningDeadline, WaitLimits.Shortest, WaitLimits.Longest);
            return ValidateOptionsResult.Fail(MessageText.Format(SettingsMessage.CameraDeadlineOutsideLimits,
                deadline));
        }

        if (KeyOutside(options) is not { } key)
            return ValidateOptionsResult.Success;

        var outside = new FeedSettingOutsideLimitsHoles(key);
        return ValidateOptionsResult.Fail(MessageText.Format(SettingsMessage.FeedSettingOutsideLimits, outside));
    }

    /// <summary>
    /// The key of the first setting an open camera can't take, or none. A camera of single photos keeps every size its
    /// own limits allow.
    /// </summary>
    private string? KeyOutside(CameraFeedOptions options)
    {
        var photo = options.KeepOpen ? still.Value.ToSettings() : new StillSettings();
        return options.ToSettings(photo).FindSettingOutside() switch
        {
            null => null,
            nameof(FeedSettings.PicturesPerSecond) =>
                CameraFeedOptions.KeyOf(nameof(CameraFeedOptions.PicturesPerSecond)),
            var size => CameraStillOptions.KeyOf(size)
        };
    }
}
