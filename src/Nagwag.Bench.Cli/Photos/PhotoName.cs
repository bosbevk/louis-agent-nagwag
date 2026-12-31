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
    private const string PageStart = "photos";
    private const string PageEnding = ".html";

    /// <summary>What a copy with marks has more than its photo.</summary>
    private const string Marked = "-marked";

    private const string TimeFormat = "yyyyMMdd'T'HHmmss'Z'";

    /// <summary>How many letters of chance keep two photos of one second apart.</summary>
    private const int ChanceLetters = 16;

    private static readonly SearchValues<char> LettersOfChance = SearchValues.Create("0123456789abcdef");

    /// <summary>A new name for a photo kept at this moment.</summary>
    public static string Of(DateTimeOffset kept) => $"{Start}-{TimeAndChance(kept)}{Ending}";

    /// <summary>A new name for a page with several photos on it.</summary>
    public static string OfPage(DateTimeOffset kept) => $"{PageStart}-{TimeAndChance(kept)}{PageEnding}";

    /// <summary>The name of the copy with marks on it, which stands right beside this photo's own.</summary>
    public static string OfMarked(string photo) => $"{photo[..^Ending.Length]}{Marked}{Ending}";

    /// <summary>Whether a file's name is one of ours, and so may be cleaned up.</summary>
    public static bool IsOurs(string name) =>
        name.EndsWith(PageEnding, StringComparison.Ordinal)
            ? IsOurs(name[..^PageEnding.Length], PageStart)
            : name.EndsWith(Ending, StringComparison.Ordinal) && IsOurs(TakeOffMarked(name[..^Ending.Length]), Start);

    private static bool IsOurs(string bare, string start) =>
        bare.Split('-') is [var first, var time, { Length: ChanceLetters } chance]
        && first == start
        && DateTime.TryParseExact(time, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
        && !chance.AsSpan().ContainsAnyExcept(LettersOfChance);

    private static string TimeAndChance(DateTimeOffset kept)
    {
        var time = kept.UtcDateTime.ToString(TimeFormat, CultureInfo.InvariantCulture);
        return $"{time}-{RandomNumberGenerator.GetHexString(ChanceLetters, lowercase: true)}";
    }

    /// <summary>The photo's own name, without what a copy of it has more.</summary>
    private static string TakeOffMarked(string name) =>
        name.EndsWith(Marked, StringComparison.Ordinal) ? name[..^Marked.Length] : name;
}
