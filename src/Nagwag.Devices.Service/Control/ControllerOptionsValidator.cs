using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Service.Messages.ControllerSettings;
using Nagwag.Devices.Service.Messages.ControllerSettings.Holes;
using Nagwag.Devices.Service.Messages.ControllerSettings.Holes.Sampling;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Ranges;

namespace Nagwag.Devices.Service.Control;

/// <summary>
/// Checks the controller's numbers as the service starts: each that has a range is inside it, and of the others each
/// wait is one the device's clock can make and each number more than zero. The sensors are read faster than the window
/// that judges them and than the motion sensor holds a sighting, Recovery turns back before its clear period ends, the
/// sweep step fits the camera's pan range, and the interaction distance is within the radar's own reach.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class ControllerOptionsValidator(
    IOptions<CameraOptions> camera,
    IPresenceSensor presence,
    PresenceLimits limits)
    : IValidateOptions<ControllerOptions>
{
    /// <summary>Passes numbers that keep every rule, and names each rule any of them breaks.</summary>
    public ValidateOptionsResult Validate(string? name, ControllerOptions options)
    {
        string?[] outsideRanges =
        [
            RangeRefusal.Find(ControllerOptions.KeyOf(nameof(options.NewVisitAfter)), options.NewVisitAfter,
                ControllerOptions.NewVisitAfterRange),
            RangeRefusal.Find(ControllerOptions.KeyOf(nameof(options.FailedReadsToTell)), options.FailedReadsToTell,
                ControllerOptions.FailedReadsToTellRange)
        ];
        return RangeRefusal.ResultOf(
            [.. WaitsOutsideLimits(options), .. NotPositive(options), .. outsideRanges, .. BrokenRelations(options)]);
    }

    /// <summary>A refusal for each of the five waits the device's clock can't make, in the settings' order.</summary>
    private static IEnumerable<string> WaitsOutsideLimits(ControllerOptions options)
    {
        (string Setting, TimeSpan Wait)[] waits =
        [
            (nameof(options.CorroborationWindow), options.CorroborationWindow),
            (nameof(options.ClearPeriod), options.ClearPeriod),
            (nameof(options.PresenceSamplePeriod), options.PresenceSamplePeriod),
            (nameof(options.SweepDwell), options.SweepDwell),
            (nameof(options.RecoveryObserveTime), options.RecoveryObserveTime)
        ];

        foreach (var (setting, wait) in waits.Where(wait => !WaitLimits.Allows(wait.Wait)))
        {
            var outside = new WaitOutsideLimitsHoles(setting, Written(wait), Written(WaitLimits.Shortest),
                Written(WaitLimits.Longest));
            yield return MessageText.Format(ControllerSettingsMessage.WaitOutsideLimits, outside);
        }
    }

    /// <summary>A refusal for each of the two plain numbers that is zero or less, in the settings' order.</summary>
    private static IEnumerable<string> NotPositive(ControllerOptions options)
    {
        (string Setting, bool Positive, string Value)[] numbers =
        [
            (nameof(options.InteractionDistanceMetres), options.InteractionDistanceMetres > 0,
                Written(options.InteractionDistanceMetres)),
            (nameof(options.SweepStepDegrees), options.SweepStepDegrees > 0, Written(options.SweepStepDegrees))
        ];

        foreach (var number in numbers.Where(number => !number.Positive))
        {
            var notPositive = new SettingNotPositiveHoles(number.Setting, number.Value);
            yield return MessageText.Format(ControllerSettingsMessage.SettingNotPositive, notPositive);
        }
    }

    /// <summary>
    /// A refusal for each relation broken between the numbers, the camera's range, the motion sensor's hold and the
    /// radar's reach.
    /// </summary>
    private IEnumerable<string> BrokenRelations(ControllerOptions options)
    {
        // A gap of two sample periods counts as nobody looking, so it must be shorter than the window it would restart.
        if (options.LongestReadingGap >= options.CorroborationWindow)
        {
            var notShorter = new SamplePeriodNotShorterHoles(options.PresenceSamplePeriod, options.CorroborationWindow);
            yield return MessageText.Format(ControllerSettingsMessage.SamplePeriodNotShorter, notShorter);
        }

        // A short movement is only heard while its sighting is held, so the hold must outlast one missed sample too.
        if (options.LongestReadingGap >= limits.SightingHold)
        {
            var pastTheHold = new SamplePeriodPastTheHoldHoles(options.PresenceSamplePeriod, limits.SightingHold);
            yield return MessageText.Format(ControllerSettingsMessage.SamplePeriodPastTheHold, pastTheHold);
        }

        // Recovery turns back home once it has observed, so that must come before its clear period ends.
        if (options.RecoveryObserveTime >= options.ClearPeriod)
        {
            var notShorter = new ObserveTimeNotShorterHoles(options.RecoveryObserveTime, options.ClearPeriod);
            yield return MessageText.Format(ControllerSettingsMessage.ObserveTimeNotShorter, notShorter);
        }

        // The sweep turns on the pan alone, so its step is held to the pan's range.
        var range = camera.Value.Pan;
        if (options.SweepStepDegrees > range.MaxDegrees - range.MinDegrees)
        {
            var panKeys = CameraOptions.KeysOf(AimAxis.Pan);
            var wider = new SweepStepWiderThanRangeHoles(
                options.SweepStepDegrees,
                panKeys.Min,
                range.MinDegrees,
                panKeys.Max,
                range.MaxDegrees);
            yield return MessageText.Format(ControllerSettingsMessage.SweepStepWiderThanRange, wider);
        }

        // How far the radar can sense is its driver's own, so no setting can ask it to judge further.
        if (options.InteractionDistanceMetres > presence.RadarReachMetres)
        {
            var past = new InteractionPastRadarReachHoles(
                Written(options.InteractionDistanceMetres), Written(presence.RadarReachMetres));
            yield return MessageText.Format(ControllerSettingsMessage.InteractionPastRadarReach, past);
        }
    }

    /// <summary>A duration as the settings write it, such as 00:00:10.</summary>
    private static string Written(TimeSpan duration) => duration.ToString("c", CultureInfo.InvariantCulture);

    /// <summary>A number as the settings write it, with a point, in every culture.</summary>
    private static string Written(double number) => number.ToString(CultureInfo.InvariantCulture);
}
