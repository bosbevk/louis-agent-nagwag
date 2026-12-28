using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Messages.Settings.Holes.Stills;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Stills;

namespace Nagwag.Devices.Service.Hosting.Fitting.Checking;

/// <summary>
/// Holds the deadlines a real camera runs under above the longest its stills and the watch over its heat may take, so a
/// working camera is never marked down for being slow, nor its stop called failed while a still is being cleaned up.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class RealCameraDeadlinesValidator(IOptions<CameraStillOptions> still, RpicamLimits limits)
    : IValidateOptions<CameraOptions>, IValidateOptions<QualificationOptions>, IValidateOptions<OrderlyStopOptions>
{
    /// <summary>
    /// Passes a capture's deadline longer than a still of any kind, a cold one too: after a start that was too hot, the
    /// camera's first still is a trial, which runs under this deadline.
    /// </summary>
    public ValidateOptionsResult Validate(string? name, CameraOptions options)
    {
        // The longest of the three decides, so a deadline too short names the one that has to give. Of two alike, the
        // first is named.
        (string Setting, TimeSpan Timeout)[] kinds =
        [
            (nameof(CameraStillOptions.WarmTimeout), still.Value.WarmTimeout),
            (nameof(CameraStillOptions.ColdTimeout), still.Value.ColdTimeout),
            (nameof(CameraStillOptions.FocusTimeout), still.Value.FocusTimeout)
        ];
        var (setting, timeout) = kinds.MaxBy(kind => kind.Timeout);

        // Longer, never equal: at the same moment two clocks race, and a camera just being cleaned up could be blamed.
        var longest = limits.LongestCapture(timeout);
        if (longest < options.CaptureDeadline)
            return ValidateOptionsResult.Success;

        var outlasts = new StillOutlastsDeadlineHoles(CameraOptions.CaptureDeadlineKey, options.CaptureDeadline,
            CameraStillOptions.KeyOf(setting), timeout, longest);
        return ValidateOptionsResult.Fail(MessageText.Format(SettingsMessage.StillOutlastsDeadline, outlasts));
    }

    /// <summary>
    /// Passes a qualification's deadline longer than what the start does under it: the wait for the first round of the
    /// heat watch, then the first still, which is a cold one and may have to wait for an older camera program to go.
    /// </summary>
    public ValidateOptionsResult Validate(string? name, QualificationOptions options)
    {
        // Longer, never equal, as for a capture.
        var timeout = still.Value.ColdTimeout;
        var longest = HeatLimits.FirstRoundDeadline + limits.LongestFirstCapture(timeout);
        if (longest < options.Deadline)
            return ValidateOptionsResult.Success;

        var outlasts = new FirstStillOutlastsStartHoles(QualificationOptions.DeadlineKey, options.Deadline,
            CameraStillOptions.KeyOf(nameof(CameraStillOptions.ColdTimeout)), timeout, longest);
        return ValidateOptionsResult.Fail(MessageText.Format(SettingsMessage.FirstStillOutlastsStart, outlasts));
    }

    /// <summary>
    /// Passes a stop's deadline longer than any still may take and the heat watch after it, since whichever still is
    /// under way may need its whole time to end, and the watch ends last.
    /// </summary>
    public ValidateOptionsResult Validate(string? name, OrderlyStopOptions options)
    {
        // Any of the three kinds may be the one under way, so the longest decides. Longer, never equal, as for the
        // other deadlines. The second a stop gives a log that is stuck isn't counted: the service's own log drops a
        // line it has no room for, and could hold whoever writes only after a write of it has failed.
        TimeSpan[] timeouts = [still.Value.WarmTimeout, still.Value.ColdTimeout, still.Value.FocusTimeout];
        var longest = limits.LongestCapture(timeouts.Max()) + HeatLimits.WatchStopDeadline;
        if (longest < options.Deadline)
            return ValidateOptionsResult.Success;

        var outlasts = new StillOutlastsStopHoles(OrderlyStopOptions.DeadlineKey, options.Deadline, longest);
        return ValidateOptionsResult.Fail(MessageText.Format(SettingsMessage.StillOutlastsStop, outlasts));
    }
}
