using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Messages.HealthSettings;
using Nagwag.Devices.Service.Messages.HealthSettings.Holes;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Health.Reporting;

/// <summary>
/// Checks the refresh period and a check's deadline as the service starts: each must be a wait the device's clock can
/// make, or the service doesn't start.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class HealthOptionsValidator : IValidateOptions<HealthOptions>
{
    /// <summary>Passes waits the clock can make, and names the range for each it can't.</summary>
    public ValidateOptionsResult Validate(string? name, HealthOptions options)
    {
        string[] refusals = [.. PeriodRefusals(options.RefreshPeriod), .. DeadlineRefusals(options.CheckDeadline)];
        return refusals.Length == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(refusals);
    }

    /// <summary>The refresh period's refusal, when the clock can't make it.</summary>
    private static IEnumerable<string> PeriodRefusals(TimeSpan period)
    {
        if (WaitLimits.Allows(period))
            yield break;

        var outside = new RefreshPeriodOutsideLimitsHoles(period, WaitLimits.Shortest, WaitLimits.Longest);
        yield return MessageText.Format(HealthSettingsMessage.RefreshPeriodOutsideLimits, outside);
    }

    /// <summary>The check's deadline's refusal, when the clock can't make it.</summary>
    private static IEnumerable<string> DeadlineRefusals(TimeSpan deadline)
    {
        if (WaitLimits.Allows(deadline))
            yield break;

        var outside = new CheckDeadlineOutsideLimitsHoles(deadline, WaitLimits.Shortest, WaitLimits.Longest);
        yield return MessageText.Format(HealthSettingsMessage.CheckDeadlineOutsideLimits, outside);
    }
}
