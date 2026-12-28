using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;

namespace Nagwag.Bench.Cli.Starting.Switches;

/// <summary>
/// Reads a setting that is either true or false. One nobody wrote is told apart from one nobody can read, since the
/// second may be a no somebody misspelt.
/// </summary>
internal static class SwitchWord
{
    /// <summary>What is written there, or none where nobody wrote it.</summary>
    /// <exception cref="DamagedSettingsException">It holds anything else, a blank and a null too.</exception>
    public static bool? Read(IConfiguration settings, string name)
    {
        if (!IsWritten(settings, name)) return null;
        if (bool.TryParse(settings[name], out var isOn)) return isOn;

        var unread = new SettingKeyHoles(name);
        throw new DamagedSettingsException(SettingUserText.EyePartUnread, unread);
    }

    /// <summary>Whether anything stands there at all: a value, a null, or more settings under it.</summary>
    // A null reads just like a setting that is missing, so its section is asked which names stand in it.
    public static bool IsWritten(IConfiguration settings, string name)
    {
        var setting = settings.GetSection(name);
        return settings.GetSection(ConfigurationPath.GetParentPath(name)!).GetChildren()
            .Any(written => written.Key.Equals(setting.Key, StringComparison.OrdinalIgnoreCase));
    }
}
