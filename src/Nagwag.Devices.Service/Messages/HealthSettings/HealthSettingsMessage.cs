using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.HealthSettings.Holes;

namespace Nagwag.Devices.Service.Messages.HealthSettings;

/// <summary>Why the device's health settings were refused as the service started.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum HealthSettingsMessage
{
    [Description("""
        The health check's wait Health:RefreshPeriod is {Value}, and a wait must be from {Shortest} to {Longest}, the
        waits the device's clock can make, so the device service did not start. A duration is written as hours,
        minutes and seconds, such as "00:00:30".
        """)]
    [Holes(typeof(RefreshPeriodOutsideLimitsHoles))]
    RefreshPeriodOutsideLimits,

    [Description("""
        The health check's wait Health:CheckDeadline is {Value}, and a wait must be from {Shortest} to {Longest}, the
        waits the device's clock can make, so the device service did not start. A duration is written as hours,
        minutes and seconds, such as "00:00:05".
        """)]
    [Holes(typeof(CheckDeadlineOutsideLimitsHoles))]
    CheckDeadlineOutsideLimits
}
