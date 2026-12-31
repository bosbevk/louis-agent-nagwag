using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Messages.Settings.Holes.Feed;
using Nagwag.Devices.Service.Settings.Feed;

namespace Nagwag.Devices.Service.Hosting.Fitting.Checking;

/// <summary>
/// Holds the stop's deadline above the longest the program of a camera that is kept open may take to end, so its stop
/// is never called failed while that program still goes. A camera of single photos isn't held to it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class OpenCameraStopValidator(IOptions<CameraFeedOptions> feed, RpicamLimits limits)
    : IValidateOptions<OrderlyStopOptions>
{
    /// <summary>Passes a deadline longer than the program's ending and the heat watch's after it.</summary>
    public ValidateOptionsResult Validate(string? name, OrderlyStopOptions options)
    {
        // Longer, never equal, as for the other deadlines.
        var longest = limits.LongestEnding + HeatLimits.WatchStopDeadline;
        if (!feed.Value.KeepOpen || longest < options.Deadline)
            return ValidateOptionsResult.Success;

        var outlasts = new EndingOutlastsStopHoles(OrderlyStopOptions.DeadlineKey, options.Deadline, longest);
        return ValidateOptionsResult.Fail(MessageText.Format(SettingsMessage.EndingOutlastsStop, outlasts));
    }
}
