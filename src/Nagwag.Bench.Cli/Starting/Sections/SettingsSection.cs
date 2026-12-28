using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;

namespace Nagwag.Bench.Cli.Starting.Sections;

/// <summary>
/// Reads one section of the chat's settings strictly: a setting left out keeps its default, and anything written that
/// no setting takes, that can't be read or that lies outside its range is refused by its name, never by what it holds.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
internal static class SettingsSection
{
    /// <summary>The section of this name, each of its settings held to its rule.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static TOptions Read<TOptions>(IConfiguration settings, string name,
        IReadOnlyList<SettingRule<TOptions>> rules)
        where TOptions : new()
    {
        var section = settings.GetSection(name);
        // A null, {} or word in the section's own place leaves what stands under it, so the section itself is asked.
        // A blank there counts as left out.
        if (section is ConfigurationSection own && own.TryGetValue(null, out var held) && held != "")
        {
            var group = new SettingKeyHoles(name);
            throw new DamagedSettingsException(BenchUserText.SettingsGroupUnread, group);
        }

        var written = section.GetChildren().ToList();
        foreach (var setting in written)
            RequireReadable(setting, rules);

        var options = written.Count > 0 ? section.Get<TOptions>()! : new TOptions();
        if (rules.FirstOrDefault(rule => !rule.IsKept(options)) is not { } broken) return options;

        var range = new SettingRangeHoles($"{name}:{broken.Name}", broken.Least, broken.Most);
        throw new DamagedSettingsException(BenchUserText.SettingOutsideRange, range);
    }

    /// <summary>Refuses a key no setting has, and what can't be read as its setting's kind of value.</summary>
    private static void RequireReadable<TOptions>(IConfigurationSection setting,
        IReadOnlyList<SettingRule<TOptions>> rules)
    {
        var rule = rules.FirstOrDefault(one => one.Name.Equals(setting.Key, StringComparison.OrdinalIgnoreCase));
        if (rule is null)
        {
            var stray = new SettingKeyHoles(setting.Path);
            throw new DamagedSettingsException(BenchUserText.SettingNotTaken, stray);
        }

        // A null or a blank would be read as nought, or leave the default without a word.
        if (!setting.GetChildren().Any() && !string.IsNullOrWhiteSpace(setting.Value) && rule.CanRead(setting)) return;

        var unread = new SettingRangeHoles(setting.Path, rule.Least, rule.Most);
        throw new DamagedSettingsException(BenchUserText.SettingUnread, unread);
    }
}
