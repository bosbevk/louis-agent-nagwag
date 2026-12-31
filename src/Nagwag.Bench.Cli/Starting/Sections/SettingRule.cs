using System.Globalization;
using LouisAgent.Choices;
using Microsoft.Extensions.Configuration;
using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Bench.Cli.Starting.Sections;

/// <summary>
/// One setting of a section: its name, the two ends it may take as a person reads them, whether what is written can be
/// read as its kind of value, and whether the value lies between the ends.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
internal sealed record SettingRule<TOptions>(string Name, string Least, string Most,
    Func<IConfigurationSection, bool> CanRead, Func<TOptions, bool> IsKept)
{
    /// <summary>Whether a blank says something here, where it is otherwise refused.</summary>
    public bool MayBeBlank { get; private init; }

    /// <summary>
    /// The rule for a setting that names something, which a blank names nothing with. Its options judge the name.
    /// </summary>
    public static SettingRule<TOptions> ForName(string name) =>
        new(name, "", "", _ => true, _ => true) { MayBeBlank = true };

    /// <summary>The rule for a setting that is true or false.</summary>
    public static SettingRule<TOptions> ForSwitch(string name) =>
        new(name, "false", "true", CanBeRead<bool>, _ => true);

    /// <summary>The rule for a setting that is one of a few words, from the least of them to the most.</summary>
    public static SettingRule<TOptions> ForChoice<T>(string name)
        where T : struct, Enum
    {
        var words = SettingChoice.Names<T>().ToList();
        return new SettingRule<TOptions>(name, words[0], words[^1], CanBeRead<T>, _ => true);
    }

    /// <summary>The same for one whose blank chooses nothing. A number is never one of the words.</summary>
    public static SettingRule<TOptions> ForOptionalChoice<T>(string name)
        where T : struct, Enum =>
        ForChoice<T>(name) with
        {
            CanRead = setting => string.IsNullOrWhiteSpace(setting.Value) ||
                                 SettingChoice.TryParse<T>(setting.Value, out _),
            MayBeBlank = true
        };

    /// <summary>The rule for the setting of this name, held to this range.</summary>
    public static SettingRule<TOptions> For<T>(string name, Func<TOptions, T> read, AllowedRange<T> range)
        where T : IComparable<T> =>
        new(name, string.Create(CultureInfo.InvariantCulture, $"{range.Least}"),
            string.Create(CultureInfo.InvariantCulture, $"{range.Most}"), CanBeRead<T>,
            options => range.Allows(read(options)));

    /// <summary>The same for a setting whose blank leaves the number to the program, as leaving it out does.</summary>
    public static SettingRule<TOptions> ForOptional<T>(string name, Func<TOptions, T?> read, AllowedRange<T> range)
        where T : struct, IComparable<T> =>
        For(name, options => read(options) ?? range.Least, range) with { CanRead = CanBeRead<T?>, MayBeBlank = true };

    /// <summary>Whether .NET reads what is written here as this kind of value.</summary>
    private static bool CanBeRead<T>(IConfigurationSection setting)
    {
        // .NET's own words quote what is written, which may be a pasted key, so they are dropped here.
        try
        {
            setting.Get<T>();
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
