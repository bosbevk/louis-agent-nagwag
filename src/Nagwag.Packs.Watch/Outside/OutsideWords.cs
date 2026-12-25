using System.Globalization;
using System.Text;

namespace Nagwag.Packs.Watch.Outside;

/// <summary>Words that came from outside, an Eye's or a model's, made fit to be shown on a screen.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
internal static class OutsideWords
{
    /// <summary>
    /// The words, no more than this many letters of them, with a space for each character that would drive a screen
    /// instead of being read.
    /// </summary>
    public static string Clean(string words, int letters) =>
        // Counted by code point, since .NET keeps some of those as two and the cut must not fall between them.
        string.Concat(words.EnumerateRunes().Take(letters)
            .Select(letter => IsHidden(letter) ? " " : letter.ToString()));

    /// <summary>How many letters the words have, counted as <see cref="Clean"/> counts them.</summary>
    public static int CountLetters(string words) => words.EnumerateRunes().Count();

    /// <summary>Whether a character has no look of its own: it moves the line, colours it or turns it round.</summary>
    private static bool IsHidden(Rune letter) => Rune.GetUnicodeCategory(letter) is UnicodeCategory.Control
        or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
}
