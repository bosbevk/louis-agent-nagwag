using System.Buffers;
using System.Globalization;
using System.Security.Cryptography;

namespace Nagwag.Bench.Cli.Photos;

/// <summary>
/// The name a kept photo gets, made from our own clock and chance alone, so nothing an Eye says is in it.
/// </summary>
internal static class PhotoName
{
    private const string Start = "photo";
    private const string Ending = ".jpg";
    private const string TimeFormat = "yyyyMMdd'T'HHmmss'Z'";

    /// <summary>How many letters of chance keep two photos of one second apart.</summary>
    private const int ChanceLetters = 16;

    private static readonly SearchValues<char> LettersOfChance = SearchValues.Create("0123456789abcdef");

    /// <summary>A new name for a photo kept at this moment.</summary>
    public static string Of(DateTimeOffset kept)
    {
        var time = kept.UtcDateTime.ToString(TimeFormat, CultureInfo.InvariantCulture);
        return $"{Start}-{time}-{RandomNumberGenerator.GetHexString(ChanceLetters, lowercase: true)}{Ending}";
    }

    /// <summary>Whether a file's name is one of ours, and so may be cleaned up.</summary>
    public static bool IsOurs(string name) =>
        name.EndsWith(Ending, StringComparison.Ordinal)
        && name[..^Ending.Length].Split('-') is [Start, var time, { Length: ChanceLetters } chance]
        && DateTime.TryParseExact(time, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
        && !chance.AsSpan().ContainsAnyExcept(LettersOfChance);
}
