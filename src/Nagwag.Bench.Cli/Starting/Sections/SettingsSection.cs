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
    /// <param name="settings">The program's settings.</param>
    /// <param name="name">The section's name.</param>
    /// <param name="rules">Each setting it has, and its rule.</param>
    /// <param name="passedOver">Names a file may still hold that set nothing, whatever stands there.</param>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static TOptions Read<TOptions>(IConfiguration settings, string name,
        IReadOnlyList<SettingRule<TOptions>> rules, params IReadOnlyList<string> passedOver)
        where TOptions : new()
    {
        var written = ReadGroup(settings, name);
        foreach (var setting in written.Where(one => !passedOver.Contains(one.Key, StringComparer.OrdinalIgnoreCase)))
            RequireReadable(setting, rules);

        var options = written.Count > 0 ? EmptyBlanks(settings.GetSection(name)).Get<TOptions>()! : new TOptions();
        if (rules.FirstOrDefault(rule => !rule.IsKept(options)) is not { } broken) return options;

        var range = new SettingRangeHoles($"{name}:{broken.Name}", broken.Least, broken.Most);
        throw new DamagedSettingsException(SettingUserText.SettingOutsideRange, range);
    }

    /// <summary>
    /// Refuses whatever stands in the section of this name beside these settings or under one of them. What they hold
    /// themselves isn't looked at, for a switch that is off on any word it can't read.
    /// </summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static void RequireOnly(IConfiguration settings, string name, params IReadOnlyList<string> known)
    {
        foreach (var setting in ReadGroup(settings, name))
        {
            if (!known.Contains(setting.Path, StringComparer.OrdinalIgnoreCase)) throw NotTaken(setting);
            if (setting.GetChildren().FirstOrDefault() is { } under) throw NotTaken(under);
        }
    }

    /// <summary>
    /// Refuses whatever stands in the section of this name beside these groups. What is in one is for its own reading.
    /// </summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static void RequireGroups(IConfiguration settings, string name, params IReadOnlyList<string> known)
    {
        if (ReadGroup(settings, name).FirstOrDefault(group =>
                !known.Contains(group.Key, StringComparer.OrdinalIgnoreCase)) is { } stray) throw NotTaken(stray);
    }

    /// <summary>Which of these stand in the section of this name, by their whole names, whatever they hold.</summary>
    public static IReadOnlyList<string> FindWritten(IConfiguration settings, string name, IReadOnlyList<string> keys)
    {
        var written = settings.GetSection(name).GetChildren().Select(setting => setting.Key).ToList();
        return
        [
            .. keys.Where(key => written.Contains(key, StringComparer.OrdinalIgnoreCase)).Select(key => $"{name}:{key}")
        ];
    }

    /// <summary>The same section with each setting of only spaces empty, the one blank .NET reads as none.</summary>
    private static IConfiguration EmptyBlanks(IConfigurationSection section)
    {
        var blanks = section.GetChildren()
            .Where(setting => setting.Value is { Length: > 0 } value && string.IsNullOrWhiteSpace(value))
            .ToDictionary(setting => setting.Key, string? (_) => "");
        return blanks.Count == 0
            ? section
            : new ConfigurationBuilder().AddConfiguration(section).AddInMemoryCollection(blanks).Build();
    }

    /// <summary>What stands in the section of this name, which has to be a group of settings.</summary>
    private static List<IConfigurationSection> ReadGroup(IConfiguration settings, string name)
    {
        var section = settings.GetSection(name);
        // A null, {} or word in the section's own place leaves what stands under it, so the section itself is asked.
        // A blank there counts as left out.
        if (section is ConfigurationSection own && own.TryGetValue(null, out var held) && held != "")
        {
            var group = new SettingKeyHoles(name);
            throw new DamagedSettingsException(SettingUserText.SettingsGroupUnread, group);
        }

        return section.GetChildren().ToList();
    }

    /// <summary>What says that no setting takes this one, by its name.</summary>
    private static DamagedSettingsException NotTaken(IConfigurationSection setting)
    {
        var stray = new SettingKeyHoles(setting.Path);
        return new DamagedSettingsException(SettingUserText.SettingNotTaken, stray);
    }

    /// <summary>Refuses a key no setting has, and what can't be read as its setting's kind of value.</summary>
    private static void RequireReadable<TOptions>(IConfigurationSection setting,
        IReadOnlyList<SettingRule<TOptions>> rules)
    {
        var rule = rules.FirstOrDefault(one => one.Name.Equals(setting.Key, StringComparison.OrdinalIgnoreCase));
        if (rule is null) throw NotTaken(setting);

        // A null or a blank would be read as nought, or leave the default without a word, so only a rule that gives a
        // blank a meaning takes one.
        var isWritten = rule.MayBeBlank ? setting.Value is not null : !string.IsNullOrWhiteSpace(setting.Value);
        if (!setting.GetChildren().Any() && isWritten && rule.CanRead(setting)) return;

        var unread = new SettingRangeHoles(setting.Path, rule.Least, rule.Most);
        throw new DamagedSettingsException(SettingUserText.SettingUnread, unread);
    }
}
