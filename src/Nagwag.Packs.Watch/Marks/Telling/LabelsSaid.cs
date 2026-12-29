using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Marks.Telling;

/// <summary>
/// The letters in brackets with which an AI points at things on a photo, such as "something lies by the gate (B)".
/// </summary>
internal static partial class LabelsSaid
{
    /// <summary>The letters these words hold, each as often as it is said.</summary>
    public static IReadOnlyList<string> Find(string words) =>
        [.. Labels().Matches(words).SelectMany(LettersOf)];

    /// <summary>Whether these words hold this name, as words of their own.</summary>
    public static bool Names(string words, string name) => Regex.IsMatch(words,
        $@"(?<!\w){Regex.Escape(name)}(?!\w)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// These words with the letters that were given, and without any other. Brackets that hold none any more go too.
    /// </summary>
    public static string TakeOut(string words, IReadOnlyCollection<string> given) => Labels().Replace(words, label =>
    {
        string[] all = [.. LettersOf(label)];
        string[] kept = [.. all.Where(given.Contains)];
        if (kept.Length == all.Length) return label.Value;

        // The space before them and the brackets themselves stay as they were said.
        var opening = label.Value[..(label.Groups["before"].Length + 1)];
        return kept.Length == 0 ? "" : $"{opening}{string.Join(", ", kept)}{label.Value[^1]}";
    });

    /// <summary>The words without a pointer that was cut off at their end.</summary>
    public static string TakeOutHalf(string words) => HalfALabel().Replace(words, "");

    /// <summary>The letters in one pair of brackets.</summary>
    private static IEnumerable<string> LettersOf(Match label) =>
        label.Groups["letter"].Captures.Select(letter => letter.Value);

    /// <summary>One capital in brackets, or several with something between them.</summary>
    [GeneratedRegex(
        @"(?<before>\s?)[(\[]\s*(?<letter>[A-Z])(?:\s*(?:,\s*and|,|/|and|or|&)\s*(?<letter>[A-Z]))*\s*[)\]]")]
    private static partial Regex Labels();

    /// <summary>Such brackets that were never closed.</summary>
    [GeneratedRegex(@"\s?[(\[]\s*(?:[A-Z][A-Z,/&\sandor]*)?\z")]
    private static partial Regex HalfALabel();
}
