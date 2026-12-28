using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Starting.Sections;
using Nagwag.Packs.Watch.Reading;

namespace Nagwag.Bench.Cli.Starting.Models;

/// <summary>
/// Whether each model sees pictures, from a section of our own beside <c>Llm</c>, by the profile's name, since the
/// framework keeps nothing about pictures.
/// </summary>
internal static class ModelPictures
{
    /// <summary>The section that holds it.</summary>
    public const string Section = "ModelPictures";

    private const string CanSee = "CanSee";

    /// <summary>What is known of this profile's model.</summary>
    /// <exception cref="DamagedSettingsException">It holds a word that says none of the three.</exception>
    public static PictureSight SightOf(IConfiguration settings, string profile) =>
        Read(settings, ConfigurationPath.Combine(Section, profile, CanSee));

    /// <summary>Refuses a setting nobody has and a word nobody knows, for every profile named there.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static void RequireReadable(IConfiguration settings)
    {
        foreach (var profile in settings.GetSection(Section).GetChildren())
        {
            SettingsSection.RequireOnly(settings, profile.Path, ConfigurationPath.Combine(profile.Path, CanSee));
            SightOf(settings, profile.Key);
        }
    }

    /// <summary>The word of one setting. A missing or blank one is that nobody has tried.</summary>
    private static PictureSight Read(IConfiguration settings, string name) =>
        settings[name]?.Trim().ToLowerInvariant() switch
        {
            null or "" or "untried" => PictureSight.Untried,
            "yes" => PictureSight.Yes,
            "no" => PictureSight.No,
            _ => throw new DamagedSettingsException(SettingUserText.SightUnread, new SettingKeyHoles(name))
        };
}
