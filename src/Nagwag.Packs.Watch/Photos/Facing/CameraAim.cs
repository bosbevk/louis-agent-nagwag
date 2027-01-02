using System.Globalization;
using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Photos.Facing;

/// <summary>Where the camera faced, as the Eye says it in its sentence about a photo.</summary>
internal static partial class CameraAim
{
    /// <summary>How many degrees the camera may face otherwise and still show the same view.</summary>
    private const double SameView = 1;

    /// <summary>Whether the Eye's sentence says where the camera faced.</summary>
    public static bool IsSaid(string said) => Aim.IsMatch(said);

    /// <summary>Whether the Eye says of both photos where the camera faced, and that differs.</summary>
    public static bool HasTurned(string before, string now) =>
        (Aim.Match(before), Aim.Match(now)) is ({ Success: true } then, { Success: true } here) &&
        (DegreesApart(then, here, "pan") > SameView || DegreesApart(then, here, "tilt") > SameView);

    private static double DegreesApart(Match one, Match other, string angle) => Math.Abs(
        double.Parse(one.Groups[angle].Value, CultureInfo.InvariantCulture) -
        double.Parse(other.Groups[angle].Value, CultureInfo.InvariantCulture));

    /// <summary>"Facing pan 12.5 and tilt -3 degrees", as the Eye says it of a photo.</summary>
    [GeneratedRegex(@"\bpan (?<pan>-?\d{1,4}(?:\.\d{1,6})?) and tilt (?<tilt>-?\d{1,4}(?:\.\d{1,6})?)\b",
        RegexOptions.CultureInvariant)]
    private static partial Regex Aim { get; }
}
