using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.ControllerSettings.Holes;
using Nagwag.Devices.Service.Messages.ControllerSettings.Holes.Sampling;

namespace Nagwag.Devices.Service.Messages.ControllerSettings;

/// <summary>
/// Why a number the camera's controller runs by was refused as the service started, read by whoever runs it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum ControllerSettingsMessage
{
    [Description("""
        The controller's setting Controller:{Setting} is {Value}, and it must be more than zero, so the device
        service did not start. A duration is written as hours, minutes and seconds, such as "00:00:10".
        """)]
    [Holes(typeof(SettingNotPositiveHoles))]
    SettingNotPositive,

    [Description("""
        The controller's wait Controller:{Setting} is {Value}, and a wait must be from {Shortest} to {Longest}, the
        waits the device's clock can make, so the device service did not start. A duration is written as hours,
        minutes and seconds, such as "00:00:10".
        """)]
    [Holes(typeof(WaitOutsideLimitsHoles))]
    WaitOutsideLimits,

    [Description("""
        The presence sensors are read every {SamplePeriod}, Controller:PresenceSamplePeriod, and two of those aren't
        shorter than the corroboration window, Controller:CorroborationWindow {CorroborationWindow}, so one late
        reading could end a visit. So the device service did not start.
        """)]
    [Holes(typeof(SamplePeriodNotShorterHoles))]
    SamplePeriodNotShorter,

    [Description("""
        The presence sensors are read every {SamplePeriod}, Controller:PresenceSamplePeriod, and two of those aren't
        shorter than the {SightingHold} the motion sensor's driver holds a sighting, so a short movement could be
        missed. So the device service did not start.
        """)]
    [Holes(typeof(SamplePeriodPastTheHoldHoles))]
    SamplePeriodPastTheHold,

    [Description("""
        Recovery holds its view for {ObserveTime}, Controller:RecoveryObserveTime, which isn't shorter than its clear
        period, Controller:ClearPeriod {ClearPeriod}, so the camera would never turn back home. So the
        device service did not start.
        """)]
    [Holes(typeof(ObserveTimeNotShorterHoles))]
    ObserveTimeNotShorter,

    [Description("""
        Watching's sweep step, Controller:SweepStepDegrees {SweepStepDegrees}, is wider than the camera's pan range in
        the settings, {MinKey} {MinDegrees} to {MaxKey} {MaxDegrees}. So the device service did not start.
        """)]
    [Holes(typeof(SweepStepWiderThanRangeHoles))]
    SweepStepWiderThanRange,

    [Description("""
        The interaction distance, Controller:InteractionDistanceMetres {InteractionDistanceMetres} metres, is past
        what the radar can sense, {RadarReachMetres} metres. So the device service did not start.
        """)]
    [Holes(typeof(InteractionPastRadarReachHoles))]
    InteractionPastRadarReach
}
