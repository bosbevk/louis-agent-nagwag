using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Messages.Settings.Holes.Feed;
using Nagwag.Devices.Service.Settings.Feed;
using Nagwag.Devices.Service.Settings.Stills;

namespace Nagwag.Devices.Service.Hosting.Fitting.Checking;

/// <summary>
/// Holds the time a real camera that is kept open has to prove itself above the longest that may take, so a slow but
/// working one is never marked down. A camera of single photos isn't held to it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class OpenCameraProofValidator(
    IOptions<CameraStillOptions> still, RpicamLimits limits, FeedLimits feedLimits)
    : IValidateOptions<CameraFeedOptions>
{
    /// <summary>
    /// Passes a deadline longer than a whole proof: the first reading of the Pi, the wait for an older program, the
    /// opening and the ending. Too hot to open, it proves itself with a single still, which must fit as well.
    /// </summary>
    public ValidateOptionsResult Validate(string? name, CameraFeedOptions options)
    {
        if (!options.KeepOpen)
            return ValidateOptionsResult.Success;

        // Longer, never equal: at the same moment two clocks race, and a camera just being ended could be blamed.
        var opening = limits.LongestFirstOpening(feedLimits.LongestOpening);
        var single = limits.LongestFirstCapture(still.Value.ColdTimeout);
        var longest = HeatLimits.FirstRoundDeadline + (opening > single ? opening : single);
        if (longest < options.OpeningDeadline)
            return ValidateOptionsResult.Success;

        var outlasts = new OpeningOutlastsDeadlineHoles(CameraFeedOptions.OpeningDeadlineKey, options.OpeningDeadline,
            longest);
        return ValidateOptionsResult.Fail(MessageText.Format(SettingsMessage.OpeningOutlastsDeadline, outlasts));
    }
}
