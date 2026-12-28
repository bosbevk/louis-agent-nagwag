using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;

namespace Nagwag.Bench.Cli.Starting.Switches;

/// <summary>
/// Whether the AI is woken when the Eye's sensors notice something, looks by itself and tells the person what it is.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public static class LookSwitch
{
    /// <summary>The setting that holds it.</summary>
    public const string Setting = "Pictures:LookByThemselves";

    /// <summary>What it is where nobody set it, the same as in the program's own settings file.</summary>
    public const bool Default = false;

    /// <summary>Whether it is on. One left out, null or blank is as the program's own file has it.</summary>
    /// <exception cref="DamagedSettingsException">Something else than true or false is written there.</exception>
    public static bool IsOn(IConfiguration settings)
    {
        var written = settings[Setting];
        if (string.IsNullOrWhiteSpace(written)) return Default;
        if (bool.TryParse(written, out var isOn)) return isOn;

        var unread = new SettingKeyHoles(Setting);
        throw new DamagedSettingsException(SettingUserText.EyePartUnread, unread);
    }
}
