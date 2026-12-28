using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Settings.Ranges;

namespace Nagwag.Devices.Service.Health.Reporting;

/// <summary>
/// Checks the refresh period and a check's deadline as the service starts: with either outside what it may be, the
/// service doesn't start.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class HealthOptionsValidator : IValidateOptions<HealthOptions>
{
    /// <summary>Passes times inside their ranges, and names the key and the range for each that isn't.</summary>
    public ValidateOptionsResult Validate(string? name, HealthOptions options) =>
        RangeRefusal.ResultOf(
            RangeRefusal.Find(HealthOptions.KeyOf(nameof(options.RefreshPeriod)), options.RefreshPeriod,
                HealthOptions.RefreshPeriodRange),
            RangeRefusal.Find(HealthOptions.KeyOf(nameof(options.CheckDeadline)), options.CheckDeadline,
                HealthOptions.CheckDeadlineRange));
}
