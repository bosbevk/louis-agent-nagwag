using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Messages.Settings.Holes.Stills;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Stills;

namespace Nagwag.Devices.Service.Hosting.Fitting;

/// <summary>
/// Holds the deadlines a real camera runs under above the longest its stills may take, so a working camera is never
/// marked down for being slow, nor its stop called failed while a still is being cleaned up.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class RealCameraDeadlinesValidator(IOptions<CameraStillOptions> still, RpicamLimits limits)
    : IValidateOptions<CameraOptions>, IValidateOptions<QualificationOptions>, IValidateOptions<OrderlyStopOptions>
{
    /// <summary>
    /// Passes a capture's deadline longer than a warm still and than one that looks for focus, the only kinds a
    /// caller's capture ever runs, since the start's own still has warmed the camera before any is let in.
    /// </summary>
    public ValidateOptionsResult Validate(string? name, CameraOptions options)
    {
        // The longer of the two decides, so a deadline too short names the one that has to give.
        var (setting, timeout) = still.Value.FocusTimeout > still.Value.WarmTimeout
            ? (nameof(CameraStillOptions.FocusTimeout), still.Value.FocusTimeout)
            : (nameof(CameraStillOptions.WarmTimeout), still.Value.WarmTimeout);
        return ResultOf(CameraOptions.CaptureDeadlineKey, options.CaptureDeadline, setting, timeout);
    }

    /// <summary>Passes a qualification's deadline longer than the cold still the start takes under it.</summary>
    public ValidateOptionsResult Validate(string? name, QualificationOptions options) =>
        ResultOf(QualificationOptions.DeadlineKey, options.Deadline, nameof(CameraStillOptions.ColdTimeout),
            still.Value.ColdTimeout);

    /// <summary>
    /// Passes a stop's deadline longer than a stuck still takes to be cleaned up, the least a stop can work with.
    /// </summary>
    public ValidateOptionsResult Validate(string? name, OrderlyStopOptions options)
    {
        // The stop calls the still off at once, so only the clean-up counts, never the still's own time. Longer, never
        // equal, as for the other deadlines. Every other stop shares this one deadline, so passing is no promise.
        if (limits.ReapBound < options.Deadline)
            return ValidateOptionsResult.Success;

        var outlasts = new StillOutlastsStopHoles(OrderlyStopOptions.DeadlineKey, options.Deadline, limits.ReapBound);
        return ValidateOptionsResult.Fail(MessageText.Format(SettingsMessage.StillOutlastsStop, outlasts));
    }

    /// <summary>Passes a deadline longer than this still may ever take, or names both settings.</summary>
    private ValidateOptionsResult ResultOf(string deadlineKey, TimeSpan deadline, string timeoutSetting,
        TimeSpan timeout)
    {
        // Longer, never equal: at the same moment two clocks race, and a camera just being cleaned up could be blamed.
        var longest = limits.LongestCapture(timeout);
        if (longest < deadline)
            return ValidateOptionsResult.Success;

        var outlasts = new StillOutlastsDeadlineHoles(deadlineKey, deadline, CameraStillOptions.KeyOf(timeoutSetting),
            timeout, longest);
        return ValidateOptionsResult.Fail(MessageText.Format(SettingsMessage.StillOutlastsDeadline, outlasts));
    }
}
