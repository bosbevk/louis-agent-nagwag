using System.Globalization;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Starting.Sections;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Reading;

namespace Nagwag.Bench.Cli.Starting.Models;

/// <summary>
/// Whether each model sees pictures, and whether it can say where in one something is, from a section of our own beside
/// <c>Llm</c>, by the profile's name, since the framework keeps nothing about pictures.
/// </summary>
internal static class ModelPictures
{
    /// <summary>The section that holds it.</summary>
    public const string Section = "ModelPictures";

    private const string CanSee = "CanSee";
    private const string Places = "Places";
    private const string LongestSide = "LongestSide";
    private const string MostTokens = "MostTokens";

    /// <summary>What is known of this profile's model.</summary>
    /// <exception cref="DamagedSettingsException">It holds a word that says none of the three.</exception>
    public static PictureSight SightOf(IConfiguration settings, string profile) =>
        Read(settings, ConfigurationPath.Combine(Section, profile, CanSee));

    /// <summary>
    /// How this profile's model says places in a picture; none when it gives none, or nothing is known of it. The two
    /// sizes are for one that counts in pixels. Left there from such a model, they do no harm to another.
    /// </summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static IPlaceWay? PlacesOf(IConfiguration settings, string profile)
    {
        var places = ConfigurationPath.Combine(Section, profile, Places);
        return settings[places]?.Trim().ToLowerInvariant() switch
        {
            null or "" or "none" => null,
            "pixels" => SeenLimits.Of(ReadSize(settings, ConfigurationPath.Combine(Section, profile, LongestSide)),
                ReadSize(settings, ConfigurationPath.Combine(Section, profile, MostTokens))),
            "thousandths" => new Thousandths(),
            _ => throw new DamagedSettingsException(SettingUserText.PlacesUnread, new SettingKeyHoles(places))
        };
    }

    /// <summary>Refuses a setting nobody has and a word nobody knows, for every profile named there.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static void RequireReadable(IConfiguration settings)
    {
        foreach (var profile in settings.GetSection(Section).GetChildren())
        {
            string[] known = [CanSee, Places, LongestSide, MostTokens];
            SettingsSection.RequireOnly(settings, profile.Path,
                [.. known.Select(name => ConfigurationPath.Combine(profile.Path, name))]);
            SightOf(settings, profile.Key);
            PlacesOf(settings, profile.Key);
        }
    }

    /// <summary>A size that has to be there: a whole number above 0.</summary>
    private static int ReadSize(IConfiguration settings, string name) =>
        int.TryParse(settings[name], NumberStyles.None, CultureInfo.InvariantCulture, out var size) && size > 0
            ? size
            : throw new DamagedSettingsException(SettingUserText.SeenSizeUnread, new SettingKeyHoles(name));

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
