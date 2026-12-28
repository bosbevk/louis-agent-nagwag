using Microsoft.Extensions.Configuration;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Starting.Sections;

/// <summary>How long the chat waits to hear how the Eye is and how big the reply may be.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record EyeHealthOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "EyeHealth";

    /// <summary>How long the whole read may take, at the start and on each typed line.</summary>
    public TimeSpan Patience { get; init; } = EyeHealthLimits.Default.Patience;

    /// <summary>The most bytes one reply of the Eye's may hold.</summary>
    public int ReplyBytes { get; init; } = EyeHealthLimits.Default.ReplyBytes;

    /// <summary>Each setting and its range.</summary>
    private static IReadOnlyList<SettingRule<EyeHealthOptions>> Rules =>
    [
        SettingRule<EyeHealthOptions>.For(nameof(Patience), options => options.Patience, EyeHealthLimits.PatienceRange),
        SettingRule<EyeHealthOptions>.For(nameof(ReplyBytes), options => options.ReplyBytes,
            EyeHealthLimits.ReplyBytesRange)
    ];

    /// <summary>The settings, at their defaults where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static EyeHealthOptions ReadFrom(IConfiguration settings) =>
        SettingsSection.Read(settings, Section, Rules);

    /// <summary>The limits the pack's health reader keeps to.</summary>
    public EyeHealthLimits ToLimits() => new(Patience, ReplyBytes);
}
