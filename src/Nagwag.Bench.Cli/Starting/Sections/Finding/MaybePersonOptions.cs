using Microsoft.Extensions.Configuration;
using Nagwag.Packs.Watch.Spotting.Maybe;

namespace Nagwag.Bench.Cli.Starting.Sections.Finding;

/// <summary>How long somebody who only may be there is looked at, and how often a person hears of them.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record MaybePersonOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "MaybePerson";

    /// <summary>How long it has to stand still, with nobody seen in it, before it is muted.</summary>
    public TimeSpan SettledAfter { get; init; } = MaybeLimits.Default.SettledAfter;

    /// <summary>How often a muted one is looked at again.</summary>
    public TimeSpan RecheckEvery { get; init; } = MaybeLimits.Default.RecheckEvery;

    /// <summary>How long after it was told one that is still there is told again.</summary>
    public TimeSpan ToldAgainAfter { get; init; } = MaybeLimits.Default.ToldAgainAfter;

    /// <summary>The least time between two lines about any of them.</summary>
    public TimeSpan LinesEvery { get; init; } = MaybeLimits.Default.LinesEvery;

    /// <summary>Each setting and its range.</summary>
    private static IReadOnlyList<SettingRule<MaybePersonOptions>> Rules =>
    [
        SettingRule<MaybePersonOptions>.For(nameof(SettledAfter), options => options.SettledAfter,
            MaybeLimits.SettledAfterRange),
        SettingRule<MaybePersonOptions>.For(nameof(RecheckEvery), options => options.RecheckEvery,
            MaybeLimits.RecheckEveryRange),
        SettingRule<MaybePersonOptions>.For(nameof(ToldAgainAfter), options => options.ToldAgainAfter,
            MaybeLimits.ToldAgainAfterRange),
        SettingRule<MaybePersonOptions>.For(nameof(LinesEvery), options => options.LinesEvery,
            MaybeLimits.LinesEveryRange)
    ];

    /// <summary>The settings, at their defaults where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static MaybePersonOptions ReadFrom(IConfiguration settings) =>
        SettingsSection.Read(settings, Section, Rules);

    /// <summary>What the watch keeps to.</summary>
    public MaybeLimits ToLimits() => new(SettledAfter, RecheckEvery, ToldAgainAfter, LinesEvery);
}
