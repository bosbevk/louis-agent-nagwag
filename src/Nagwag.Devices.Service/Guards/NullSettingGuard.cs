namespace Nagwag.Devices.Service.Guards;

/// <summary>
/// Finds a setting that is there but holds nothing, which .NET would read as zero or as an enum's first choice instead
/// of the default.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public static class NullSettingGuard
{
    /// <summary>Finds the first setting in these sections that is null or an empty object, by its whole key.</summary>
    public static bool TryFindNull(IConfiguration configuration, IEnumerable<string> sections, out string key)
    {
        // The walk starts from what is there. GetSection answers for a section nobody wrote too, with nothing in it,
        // and that would look the same as a null.
        var ours = configuration.GetChildren()
            .Where(section => sections.Contains(section.Key, StringComparer.OrdinalIgnoreCase));

        key = ours.Select(NullUnder).FirstOrDefault(found => found is not null) ?? string.Empty;
        return key.Length > 0;
    }

    /// <summary>The whole key of the first setting at or below this point that holds nothing, or none.</summary>
    private static string? NullUnder(IConfigurationSection section)
    {
        // Each key is asked for its own value first, since a null can stand over what another source put beneath it.
        if (HoldsNull(section))
            return section.Path;

        return section.GetChildren().Select(NullUnder).FirstOrDefault(found => found is not null);
    }

    /// <summary>
    /// Whether a null stands at this very key; one with no value of its own, or an empty text, holds none.
    /// </summary>
    private static bool HoldsNull(IConfigurationSection section) =>
        section is ConfigurationSection own && own.TryGetValue(null, out var value) && value is null;
}
