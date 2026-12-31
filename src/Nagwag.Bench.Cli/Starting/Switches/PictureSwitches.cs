using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting.Sections;

namespace Nagwag.Bench.Cli.Starting.Switches;

/// <summary>
/// The section of the person's four switches for pictures, which holds nothing else but the old name of one.
/// </summary>
internal static class PictureSwitches
{
    private const string Section = "Pictures";

    /// <summary>
    /// Refuses a switch no setting has, since a misspelt one would change nothing and nobody would know why. What they
    /// themselves hold isn't looked at here.
    /// </summary>
    /// <exception cref="DamagedSettingsException">Something else is written there.</exception>
    public static void RequireNoOther(IConfiguration settings) =>
        SettingsSection.RequireOnly(settings, Section, PictureConsent.Setting, PictureConsent.OldSetting,
            PictureConsent.StayHere, EventPhotoSwitch.Setting, LookSwitch.Setting);
}
