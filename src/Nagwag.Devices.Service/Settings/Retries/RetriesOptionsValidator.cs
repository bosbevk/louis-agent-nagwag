using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Settings.Ranges;

namespace Nagwag.Devices.Service.Settings.Retries;

/// <summary>Checks as the service starts that each number of its waits and tries is in its range.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class RetriesOptionsValidator : IValidateOptions<RetriesOptions>
{
    /// <summary>Passes numbers inside their ranges, and names each that isn't.</summary>
    public ValidateOptionsResult Validate(string? name, RetriesOptions options) =>
        RangeRefusal.ResultOf(
            RangeRefusal.Find(RetriesOptions.KeyOf(nameof(options.BoardFirstWait)), options.BoardFirstWait,
                RetriesOptions.BoardFirstWaitRange),
            RangeRefusal.Find(RetriesOptions.KeyOf(nameof(options.BoardLongestWait)), options.BoardLongestWait,
                RetriesOptions.BoardLongestWaitRange),
            RangeRefusal.Find(RetriesOptions.KeyOf(nameof(options.WorkTriesAgain)), options.WorkTriesAgain,
                RetriesOptions.WorkTriesAgainRange),
            RangeRefusal.Find(RetriesOptions.KeyOf(nameof(options.CameraLookPeriod)), options.CameraLookPeriod,
                RetriesOptions.CameraLookPeriodRange),
            RangeRefusal.Find(RetriesOptions.KeyOf(nameof(options.LongestPinRelease)), options.LongestPinRelease,
                RetriesOptions.LongestPinReleaseRange));
}
