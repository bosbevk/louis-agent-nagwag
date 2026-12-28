using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Waking.Lines;

/// <summary>Where a line that was cut to its bound ends.</summary>
internal static partial class CutLine
{
    /// <summary>What says that a line goes on past its last word.</summary>
    private const string GoesOn = "...";

    /// <summary>
    /// The cut line, ending at its last whole sentence. With no whole sentence to end at, it ends at its last whole
    /// word, and says that it goes on.
    /// </summary>
    /// <param name="whole">The line before it was cut.</param>
    /// <param name="cut">Its start, as far as the bound let it.</param>
    /// <param name="mayStopAt">Whether these sentences are enough, which they aren't if that loses anybody.</param>
    public static string End(string whole, string cut, Func<string, bool> mayStopAt)
    {
        var end = SentenceEnd().Matches(whole).Select(found => found.Index + found.Length)
            .LastOrDefault(length => length <= cut.Length);
        if (end > 0 && mayStopAt(whole[..end])) return whole[..end];

        var words = cut;
        var lastSpace = cut.LastIndexOf(' ');
        if (lastSpace > 0 && !char.IsWhiteSpace(whole[cut.Length])) words = cut[..lastSpace];
        words = words.TrimEnd(' ', ',', ';', ':', '-', '(');
        return Ended().IsMatch(words) ? words : $"{words}{GoesOn}";
    }

    /// <summary>
    /// Where a sentence ends: its mark, with any quote or bracket that closes after it, and then a space, so the dot
    /// inside a number ends none.
    /// </summary>
    [GeneratedRegex("""[.!?]["'”’)\]]*(?=\s)""")]
    private static partial Regex SentenceEnd();

    /// <summary>Words that already end a sentence.</summary>
    [GeneratedRegex("""[.!?]["'”’)\]]*$""")]
    private static partial Regex Ended();
}
