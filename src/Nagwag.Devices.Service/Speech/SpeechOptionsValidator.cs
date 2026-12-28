using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Settings.Ranges;

namespace Nagwag.Devices.Service.Speech;

/// <summary>Checks as the service starts that each number for the speaker is in its range.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class SpeechOptionsValidator : IValidateOptions<SpeechOptions>
{
    /// <summary>Passes numbers inside their ranges, and names each that isn't.</summary>
    public ValidateOptionsResult Validate(string? name, SpeechOptions options) =>
        RangeRefusal.ResultOf(
            RangeRefusal.Find(SpeechOptions.KeyOf(nameof(SpeechOptions.MaxCharacters)),
                options.MaxCharacters, SpeechLimits.MaxCharactersRange),
            RangeRefusal.Find(SpeechOptions.KeyOf(nameof(SpeechOptions.Deadline)),
                options.Deadline, SpeechLimits.DeadlineRange),
            RangeRefusal.Find(SpeechOptions.KeyOf(nameof(SpeechOptions.Cooldown)),
                options.Cooldown, SpeechLimits.CooldownRange),
            RangeRefusal.Find(SpeechOptions.KeyOf(nameof(SpeechOptions.VolumePercent)),
                options.VolumePercent, SpeechLimits.VolumePercentRange));
}
