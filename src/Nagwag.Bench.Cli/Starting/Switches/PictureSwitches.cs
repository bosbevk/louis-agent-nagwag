using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting.Sections;

namespace Nagwag.Bench.Cli.Starting.Switches;

/// <summary>The section of the person's two switches for pictures, which holds nothing else.</summary>
internal static class PictureSwitches
{
    private const string Section = "Pictures";

    /// <summary>
    /// Refuses a switch no setting has, since a misspelt one would stay off and nobody would know why. What the two
    /// themselves hold isn't looked at: a word they can't read is off.
    /// </summary>
    /// <exception cref="DamagedSettingsException">Something else is written there.</exception>
    public static void RequireNoOther(IConfiguration settings) =>
        SettingsSection.RequireOnly(settings, Section, PictureConsent.Setting, EventPhotoSwitch.Setting);
}
