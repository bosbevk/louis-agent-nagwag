using Microsoft.Extensions.Options;

namespace Nagwag.Devices.Service.Speech;

/// <summary>How much the speaker may say and how loud, for how long and with what rest between utterances.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record SpeechOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Speech";

    /// <summary>The most characters the speaker may say at once.</summary>
    public int MaxCharacters { get; init; } = SpeechLimits.Default.MaxCharacters;

    /// <summary>How long before the speaker is cut off.</summary>
    public TimeSpan Deadline { get; init; } = SpeechLimits.Default.Deadline;

    /// <summary>How long the speaker rests after it falls silent.</summary>
    public TimeSpan Cooldown { get; init; } = SpeechLimits.Default.Cooldown;

    /// <summary>How loud the speaker is, in percent.</summary>
    public int VolumePercent { get; init; } = SpeechLimits.Default.VolumePercent;

    /// <summary>The limits the speaker's tool and its turn share.</summary>
    public SpeechLimits ToLimits() =>
        SpeechLimits.Create(MaxCharacters, Deadline, Cooldown, VolumePercent);

    /// <summary>Binds the speaker's settings and refuses a key that no setting takes.</summary>
    public static OptionsBuilder<SpeechOptions> AddTo(IServiceCollection services) =>
        services.AddOptions<SpeechOptions>()
            .BindConfiguration(Section, binder => binder.ErrorOnUnknownConfiguration = true);

    /// <summary>The key that sets this setting, such as Speech:Deadline.</summary>
    public static string KeyOf(string setting) => $"{Section}:{setting}";
}
