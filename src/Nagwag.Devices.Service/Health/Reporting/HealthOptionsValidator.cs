using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Messages.HealthSettings;
using Nagwag.Devices.Service.Messages.HealthSettings.Holes;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Health.Reporting;

/// <summary>
/// Checks the refresh period as the service starts: it must be a wait the device's clock can make, or the service
/// doesn't start.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class HealthOptionsValidator : IValidateOptions<HealthOptions>
{
    /// <summary>Passes a refresh period the clock can make, and names the range when it can't.</summary>
    public ValidateOptionsResult Validate(string? name, HealthOptions options)
    {
        if (WaitLimits.Allows(options.RefreshPeriod))
            return ValidateOptionsResult.Success;

        var outside =
            new RefreshPeriodOutsideLimitsHoles(options.RefreshPeriod, WaitLimits.Shortest, WaitLimits.Longest);
        var refusal = MessageText.Format(HealthSettingsMessage.RefreshPeriodOutsideLimits, outside);
        return ValidateOptionsResult.Fail(refusal);
    }
}
