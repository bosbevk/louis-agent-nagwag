using Microsoft.Extensions.Configuration;
using Nagwag.Packs.Watch.People;

namespace Nagwag.Bench.Cli.Starting.Sections.Waking;

/// <summary>How many people the AI that is woken can know again by their number while the chat runs.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record RememberedPeopleOptions
{
    /// <summary>Where the setting sits in the program's configuration.</summary>
    public const string Section = "RememberedPeople";

    /// <summary>How many are remembered. Past it, the one not seen for longest is forgotten.</summary>
    public int Most { get; init; } = PeopleLimits.Default.Most;

    /// <summary>The setting and its range.</summary>
    private static IReadOnlyList<SettingRule<RememberedPeopleOptions>> Rules =>
        [SettingRule<RememberedPeopleOptions>.For(nameof(Most), options => options.Most, PeopleLimits.MostRange)];

    /// <summary>The setting, at its default where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static RememberedPeopleOptions ReadFrom(IConfiguration settings) =>
        SettingsSection.Read(settings, Section, Rules);

    /// <summary>The limit the pack keeps to.</summary>
    public PeopleLimits ToLimits() => new(Most);
}
