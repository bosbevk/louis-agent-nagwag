using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Settings.Ranges;

namespace Nagwag.Devices.Service.Presence.Driver;

/// <summary>Checks as the service starts that each number for the presence sensors' driver is in its range.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class PresenceSensorsOptionsValidator : IValidateOptions<PresenceSensorsOptions>
{
    /// <summary>Passes numbers inside their ranges, and names each that isn't.</summary>
    public ValidateOptionsResult Validate(string? name, PresenceSensorsOptions options) =>
        RangeRefusal.ResultOf(
            RangeRefusal.Find(PresenceSensorsOptions.KeyOf(nameof(options.LinesPeriod)), options.LinesPeriod,
                PresenceSensorsOptions.LinesPeriodRange),
            RangeRefusal.Find(PresenceSensorsOptions.KeyOf(nameof(options.LinkSilenceBound)),
                options.LinkSilenceBound, PresenceSensorsOptions.LinkSilenceBoundRange),
            RangeRefusal.Find(PresenceSensorsOptions.KeyOf(nameof(options.FaultsToLatch)), options.FaultsToLatch,
                PresenceSensorsOptions.FaultsToLatchRange),
            RangeRefusal.Find(PresenceSensorsOptions.KeyOf(nameof(options.FaultWindow)), options.FaultWindow,
                PresenceSensorsOptions.FaultWindowRange),
            RangeRefusal.Find(PresenceSensorsOptions.KeyOf(nameof(options.ReopenFirstDelay)),
                options.ReopenFirstDelay, PresenceSensorsOptions.ReopenFirstDelayRange),
            RangeRefusal.Find(PresenceSensorsOptions.KeyOf(nameof(options.ReopenMaxDelay)), options.ReopenMaxDelay,
                PresenceSensorsOptions.ReopenMaxDelayRange),
            RangeRefusal.Find(PresenceSensorsOptions.KeyOf(nameof(options.UnreadableNoteGap)),
                options.UnreadableNoteGap, PresenceSensorsOptions.UnreadableNoteGapRange));
}
