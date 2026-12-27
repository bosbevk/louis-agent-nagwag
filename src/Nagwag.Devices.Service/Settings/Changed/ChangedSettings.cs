using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Settings.Changed;
using Nagwag.Devices.Service.Messages.Settings.Changed.Holes;
using Nagwag.Devices.Service.Settings.Bench;

namespace Nagwag.Devices.Service.Settings.Changed;

/// <summary>
/// Says which settings aren't at their default, by name and never by value. A misspelt one is no setting, so it is
/// missing from what is said.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
internal static class ChangedSettings
{
    /// <summary>
    /// The one line for these settings: every one in these sections, and the bench's switch, that differs from what
    /// its options start with, in a steady order.
    /// </summary>
    public static string DescribeFrom(IConfiguration configuration, IReadOnlyDictionary<string, Type> sections)
    {
        // The names are the options' own, so nothing a person typed is ever repeated.
        var ours = sections.SelectMany(section => ChangedInGroup(
            configuration.GetSection(section.Key), section.Key, Activator.CreateInstance(section.Value)!));
        string[] bench = IsTheBenchSwitchNotOff(configuration)
            ? [$"{BenchOptions.Section}:{nameof(BenchOptions.PicturesInWatching)}"]
            : [];
        var changed = ours.Concat(bench).Order(StringComparer.Ordinal).ToList();

        if (changed.Count == 0)
            return MessageText.Template(ChangedSettingsMessage.NoneChanged);

        var named = new ChangedSettingsHoles(string.Join(", ", changed));
        return MessageText.Format(ChangedSettingsMessage.NotAtDefault, named);
    }

    /// <summary>The keys under this group whose values differ from the ones these defaults hold.</summary>
    private static IEnumerable<string> ChangedInGroup(IConfiguration written, string key, object defaults) =>
        defaults.GetType().GetProperties()
            .Where(property => property.SetMethod is { IsPublic: true })
            .SelectMany(property => ChangedAt(written.GetSection(property.Name), $"{key}:{property.Name}",
                property.PropertyType, property.GetValue(defaults)));

    /// <summary>This key if its value differs, or for a group of settings each key under it that does.</summary>
    private static IEnumerable<string> ChangedAt(
        IConfigurationSection written, string key, Type type, object? start)
    {
        // A group, such as one axis's range, is filled key by key, so it is looked at the same way.
        if (type.IsClass && type != typeof(string))
            return ChangedInGroup(written, key, start!);

        return Differs(written, type, start) ? [key] : [];
    }

    /// <summary>Whether what is written here, read as .NET reads it, is anything but the default.</summary>
    private static bool Differs(IConfigurationSection written, Type type, object? start)
    {
        // Left out, so the default is in force.
        if (written.Value is null)
            return false;

        // A setting a part reads has already stopped the start if it can't be read, so one that gets this far is one
        // nothing on this device reads, and saying so must not stop it either.
        try
        {
            return !Equals(written.Get(type), start);
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Whether the bench's picture switch says anything but false.</summary>
    private static bool IsTheBenchSwitchNotOff(IConfiguration configuration) =>
        !bool.TryParse(BenchOptions.ReadFrom(configuration).PicturesInWatching, out var isOn) || isOn;
}
