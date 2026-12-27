using System.Reflection;

namespace Nagwag.Devices.Service.Guards;

/// <summary>
/// Finds a setting that nothing takes, such as a misspelt one, which .NET would drop without a word and leave the
/// default in force.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public static class UnknownSettingGuard
{
    /// <summary>
    /// Finds the first setting in these sections, each filled into its options type, that nothing there takes, by its
    /// whole key.
    /// </summary>
    public static bool TryFindUnknown(
        IConfiguration configuration, IReadOnlyDictionary<string, Type> sections, out string key)
    {
        var found = configuration.GetChildren()
            .Select(section => UnknownInOurs(section, sections))
            .FirstOrDefault(unknown => unknown is not null);

        key = found ?? string.Empty;
        return key.Length > 0;
    }

    /// <summary>The same for one section of the settings, none when it isn't one of these.</summary>
    private static string? UnknownInOurs(IConfigurationSection section, IReadOnlyDictionary<string, Type> sections) =>
        sections.TryGetValue(section.Key, out var options) ? UnknownIn(section, options) : null;

    /// <summary>The whole key of the first thing from here down that this type has no place for, or none.</summary>
    private static string? UnknownIn(IConfigurationSection section, Type filled)
    {
        // A single value, such as a time or a word, has nothing under it to fill.
        if (!IsGroup(filled))
            return section.GetChildren().FirstOrDefault()?.Path;

        // A group is filled key by key, so a value in its own place is dropped. An empty one counts as left out.
        if (!string.IsNullOrEmpty(section.Value))
            return section.Path;

        return section.GetChildren()
            .Select(child => UnknownUnder(child, filled))
            .FirstOrDefault(unknown => unknown is not null);
    }

    /// <summary>The same for one key of a group: the key itself when the group has no setting of its name.</summary>
    private static string? UnknownUnder(IConfigurationSection child, Type group) =>
        SettingOf(group, child.Key) is { } setting ? UnknownIn(child, setting.PropertyType) : child.Path;

    /// <summary>
    /// The setting of this name, in any case, as .NET reads one: a property a key can set, never a worked-out one.
    /// </summary>
    private static PropertyInfo? SettingOf(Type group, string name)
    {
        const BindingFlags anyCase = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;
        var property = group.GetProperty(name, anyCase);
        return property?.SetMethod is { IsPublic: true } ? property : null;
    }

    /// <summary>Whether settings of this type are filled one by one, from keys of their own.</summary>
    private static bool IsGroup(Type filled) => filled.IsClass && filled != typeof(string);
}
