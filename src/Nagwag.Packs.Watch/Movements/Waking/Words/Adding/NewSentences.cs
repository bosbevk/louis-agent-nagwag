using System.Text.RegularExpressions;
using Nagwag.Packs.Watch.Movements.Story.Room;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding;

/// <summary>
/// Leaves of an AI's words the sentences that tell the person something, once the program told them of the same look.
/// What somebody wears and which things are there is in the scene and is no news, and neither is what couldn't be told.
/// Who is where, and who or what is gone, is news until the program told just that.
/// </summary>
/// <remarks>
/// A sentence stays whole or goes whole, so none is ever left broken. In doubt it stays: a line too many is better
/// than news that nobody reads.
/// </remarks>
internal static partial class NewSentences
{
    /// <summary>These words without the sentences that only say again what was read, or couldn't be told.</summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="told">What the program told of this look, as an AI and as a person reads it.</param>
    /// <param name="look">The look, which has how everybody and everything looks.</param>
    public static string Keep(string words, string told, RoomLook look)
    {
        var known = new ToldLook(Ends.Split(told), look);
        var kept = "";
        foreach (var part in Ends.Split(words.Trim()).Where(IsNews))
        {
            // Half a sentence that stands by itself now is a whole one.
            var isHalf = kept.EndsWith(';');
            if (kept.Length > 0) kept += ' ';
            kept += isHalf ? part : $"{char.ToUpperInvariant(part[0])}{part[1..]}";
        }

        return kept.EndsWith(';') ? $"{kept[..^1]}." : kept;

        bool IsNews(string part)
        {
            string? who = null;
            foreach (var clause in Clauses.Split(NotTold.Replace(part, " ")))
            {
                // "And she is at the gate" is of whom the words before it name.
                who = Subject.Match(clause) is { Success: true } named ? named.Groups["number"].Value : who;
                if (known.Lacks(clause, who)) return true;
            }

            return false;
        }
    }

    /// <summary>Where a sentence ends, or the half of one.</summary>
    [GeneratedRegex(@"(?<=[.!?;])\s+")]
    private static partial Regex Ends { get; }

    /// <summary>Where a sentence goes on about somebody else, or about them once more.</summary>
    [GeneratedRegex(@"(?:,|\b(?:and|but|while))\s+(?=(?:man|woman|child|person)\s+\d|(?:he|she|they)\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Clauses { get; }

    /// <summary>Whom a clause is about: the first one it names.</summary>
    [GeneratedRegex(@"\b(?:man|woman|child|person)\s+(?<number>\d+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Subject { get; }

    /// <summary>
    /// What couldn't be told, and that nothing changed, up to where something else begins. That somebody can't be seen
    /// any more is none of it.
    /// </summary>
    [GeneratedRegex("""
        (?:\b(?:can't|cannot|can\ not|couldn't|could\ not|unable\ to|don't|do\ not)\s+
           (?:tell|make\ out|say|know|determine|see\s+(?:what|who|where|if|whether|how|enough|clearly|well))\b |
        \b(?:hands?|face)\s+(?:can't|cannot|isn't|aren't|is\ not|are\ not)\s+(?:be\ )?(?:seen|visible|known|clear)\b |
        (?:\bwhat\b|(?:'s\ current\ |'s\ )position\b)[^,;.]*?\b(?:unknown|unclear|not\ known|not\ clear)\b |
        \b(?:not|isn't)\s+(?:known|clear|sure|certain)\b | \bun(?:known|clear)\b |
        \b(?:nothing|no)\s+(?:new|changes?|changed|has\ changed)\b)
        (?:(?!\b(?:but|while|though|although)\b|\band\s+(?:he|she|they|the|an?|man|woman|child|person|somebody)\b).)*?
        (?=[,;.!?]|$|\b(?:but|while|though|although|and)\b)
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex NotTold { get; }
}
