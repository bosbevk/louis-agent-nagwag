using System.Globalization;
using LouisAgent.Choices;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Starting.Sections;
using Nagwag.Devices.Contract.Ranges;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Doing.Asking;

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
    private const string LookSide = "LookSide";
    private const string PacketPhotos = "PacketPhotos";
    private const string PacketWay = "PacketWay";
    private const string PacketEarlierSide = "PacketEarlierSide";
    private const string PacketAnswerTokens = "PacketAnswerTokens";
    private const string PacketsAtOnce = "PacketsAtOnce";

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

    /// <summary>
    /// The longest side of the photo this profile's model reads for a look the program begins; none when it gets the
    /// photo as it was taken, which is so unless a person wrote a size.
    /// </summary>
    /// <exception cref="DamagedSettingsException">What is written there is no size, or none that is taken.</exception>
    public static int? LookSideOf(IConfiguration settings, string profile) =>
        ReadNumber(settings, profile, LookSide, ReadingLimits.FirstSideRange);

    /// <summary>
    /// How many photos this profile's model reads of a packet, the newest among them; none when it gets the collage of
    /// all the earlier ones and then the newest, which is so unless a person wrote a number.
    /// </summary>
    /// <exception cref="DamagedSettingsException">What is written there is no number that is taken.</exception>
    public static int? PacketPhotosOf(IConfiguration settings, string profile) =>
        ReadNumber(settings, profile, PacketPhotos, WakeLimits.PacketPhotosRange);

    /// <summary>
    /// How a packet's photos go to this profile's model; none leaves it to whether a person wrote how many.
    /// </summary>
    /// <exception cref="DamagedSettingsException">What is written there is none of the ways.</exception>
    public static DoingWay? PacketWayOf(IConfiguration settings, string profile)
    {
        var name = ConfigurationPath.Combine(Section, profile, PacketWay);
        if (string.IsNullOrWhiteSpace(settings[name])) return null;

        return SettingChoice.TryParse(settings[name], out DoingWay? way) && way is { } known
            ? known
            : throw new DamagedSettingsException(SettingUserText.PacketWayUnread, new SettingKeyHoles(name));
    }

    /// <summary>
    /// The longest side of each photo of a packet but the newest, where they go one by one; none has them as large as
    /// a look's.
    /// </summary>
    /// <exception cref="DamagedSettingsException">What is written there is no size, or none that is taken.</exception>
    public static int? PacketEarlierSideOf(IConfiguration settings, string profile) =>
        ReadNumber(settings, profile, PacketEarlierSide, ReadingLimits.EarlierSideRange);

    /// <summary>The most tokens this profile's model may answer about a packet; none leaves it at the usual.</summary>
    /// <exception cref="DamagedSettingsException">What is written there is no number that is taken.</exception>
    public static int? PacketAnswerTokensOf(IConfiguration settings, string profile) =>
        ReadNumber(settings, profile, PacketAnswerTokens, WakeLimits.PacketAnswerTokensRange);

    /// <summary>How many packets this profile's model reads at once; none leaves it at the usual.</summary>
    /// <exception cref="DamagedSettingsException">What is written there is no number that is taken.</exception>
    public static int? PacketsAtOnceOf(IConfiguration settings, string profile) =>
        ReadNumber(settings, profile, PacketsAtOnce, WakeLimits.PacketsAtOnceRange);

    /// <summary>Refuses a setting nobody has and a word nobody knows, for every profile named there.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static void RequireReadable(IConfiguration settings)
    {
        foreach (var profile in settings.GetSection(Section).GetChildren())
        {
            string[] known =
            [
                CanSee, Places, LongestSide, MostTokens, LookSide, PacketPhotos, PacketWay, PacketEarlierSide,
                PacketAnswerTokens, PacketsAtOnce
            ];
            SettingsSection.RequireOnly(settings, profile.Path,
                [.. known.Select(name => ConfigurationPath.Combine(profile.Path, name))]);
            SightOf(settings, profile.Key);
            PlacesOf(settings, profile.Key);
            LookSideOf(settings, profile.Key);
            PacketPhotosOf(settings, profile.Key);
            PacketWayOf(settings, profile.Key);
            PacketEarlierSideOf(settings, profile.Key);
            PacketAnswerTokensOf(settings, profile.Key);
            PacketsAtOnceOf(settings, profile.Key);
        }
    }

    /// <summary>A whole number of this profile's within its range; none when nobody wrote one.</summary>
    private static int? ReadNumber(IConfiguration settings, string profile, string setting, AllowedRange<int> range)
    {
        var name = ConfigurationPath.Combine(Section, profile, setting);
        if (string.IsNullOrWhiteSpace(settings[name])) return null;

        var holes = new SettingRangeHoles(name, range.Least.ToString(CultureInfo.InvariantCulture),
            range.Most.ToString(CultureInfo.InvariantCulture));
        if (!int.TryParse(settings[name], CultureInfo.InvariantCulture, out var number))
            throw new DamagedSettingsException(SettingUserText.SettingUnread, holes);

        return range.Allows(number)
            ? number
            : throw new DamagedSettingsException(SettingUserText.SettingOutsideRange, holes);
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
