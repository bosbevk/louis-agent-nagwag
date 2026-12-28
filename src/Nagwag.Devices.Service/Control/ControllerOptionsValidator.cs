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
/// Checks the controller's numbers as the service starts: each that has a range is inside it, and the others are ones
/// the camera can use. Each also has to fit the parts: the motion sensor's hold, the camera's pan range and the radar's
/// own reach.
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
    public ValidateOptionsResult Validate(string? name, ControllerOptions options) =>
        RangeRefusal.ResultOf(
        [
            DwellOutsideLimits(options.SweepDwell), .. NotPositive(options), .. OutsideRanges(options),
            .. BrokenRelations(options)
        ]);

    /// <summary>A refusal for the sweep's rest at each step, when the device's clock can't make that wait.</summary>
    private static string? DwellOutsideLimits(TimeSpan dwell)
    {
        if (WaitLimits.Allows(dwell))
            return null;

        var outside = new WaitOutsideLimitsHoles(nameof(ControllerOptions.SweepDwell), Written(dwell),
            Written(WaitLimits.Shortest), Written(WaitLimits.Longest));
        return MessageText.Format(ControllerSettingsMessage.WaitOutsideLimits, outside);
    }

    /// <summary>A refusal for each number outside its range, in the settings' order.</summary>
    private static IEnumerable<string?> OutsideRanges(ControllerOptions options) =>
    [
        RangeRefusal.Find(ControllerOptions.KeyOf(nameof(options.CorroborationWindow)), options.CorroborationWindow,
            ControllerOptions.CorroborationWindowRange),
        RangeRefusal.Find(ControllerOptions.KeyOf(nameof(options.NewVisitAfter)), options.NewVisitAfter,
            ControllerOptions.NewVisitAfterRange),
        RangeRefusal.Find(ControllerOptions.KeyOf(nameof(options.FailedReadsToTell)), options.FailedReadsToTell,
            ControllerOptions.FailedReadsToTellRange),
        RangeRefusal.Find(ControllerOptions.KeyOf(nameof(options.ClearPeriod)), options.ClearPeriod,
            ControllerOptions.ClearPeriodRange),
        RangeRefusal.Find(ControllerOptions.KeyOf(nameof(options.PresenceSamplePeriod)), options.PresenceSamplePeriod,
            ControllerOptions.PresenceSamplePeriodRange),
        RangeRefusal.Find(ControllerOptions.KeyOf(nameof(options.RecoveryObserveTime)), options.RecoveryObserveTime,
            ControllerOptions.RecoveryObserveTimeRange)
    ];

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
    /// A refusal for each number that doesn't fit the camera's range, the motion sensor's hold or the radar's reach.
    /// </summary>
    private IEnumerable<string> BrokenRelations(ControllerOptions options)
    {
        // A short movement is only heard while its sighting is held, so the hold must outlast one missed sample too.
        if (options.LongestReadingGap >= limits.SightingHold)
        {
            var pastTheHold = new SamplePeriodPastTheHoldHoles(options.PresenceSamplePeriod, limits.SightingHold);
            yield return MessageText.Format(ControllerSettingsMessage.SamplePeriodPastTheHold, pastTheHold);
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
