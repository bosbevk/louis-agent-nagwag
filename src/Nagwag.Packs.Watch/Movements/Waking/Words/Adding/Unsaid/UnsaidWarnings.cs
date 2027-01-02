using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid;

/// <summary>
/// Takes out of an AI's words each warning that the Looking agent never gave: a weapon, a way in that somebody tries,
/// or climbing. Who is there, where, and all else in the same sentence stays.
/// </summary>
internal static partial class UnsaidWarnings
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    private const string Somebody = @"(?:(?:man|woman|child|person)\s+\d{1,3}|somebody|he|she|they)\b";

    /// <summary>These words without such warnings.</summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="said">What the Looking agent said.</param>
    /// <param name="isWarned">Whether the program warns of something in the same look.</param>
    public static string TakeOut(string words, WarningsSaid said, bool isWarned)
    {
        List<string> kept = [];
        var (before, hasLost) = ("", false);
        foreach (var sentence in Ends.Split(words.Trim()))
        {
            // Who "climbs over it" does so to what the sentence before this names.
            var context = It.IsMatch(sentence) ? $"{before} " : "";
            var left = said.Holds(context + sentence) ? sentence : KeepRest(sentence, context, said);
            hasLost |= left != sentence;
            if (left.Length > 0) kept.Add(left);
            before = left;
        }

        var told = string.Join(' ', kept);
        // That call was for the warning that is gone.
        return hasLost && !isWarned && !BorneOutWords.Warns(told) ? GetUp.Replace(told, "") : told;
    }

    /// <summary>What is left of a sentence with such a warning in it; empty when that says nothing by itself.</summary>
    private static string KeepRest(string sentence, string context, WarningsSaid said)
    {
        var (kept, hasLost) = ("", false);
        foreach (var part in OtherSubjects.Split(sentence.TrimEnd('.', '!', '?', ';')))
        {
            var (left, isWhole) = KeepPieces(part, context + kept, said);
            hasLost |= !isWhole;
            if (!hasLost || Verb.IsMatch(left)) kept += left;
        }

        kept = Joint.Replace(kept, "", 1);
        return kept.Length == 0 || !Verb.IsMatch(kept)
            ? ""
            : $"{char.ToUpperInvariant(kept[0])}{kept[1..]}{sentence[^1]}";
    }

    /// <summary>What is left of all that a sentence says of one, and whether that is everything.</summary>
    private static (string Left, bool IsWhole) KeepPieces(string part, string before, WarningsSaid said)
    {
        var (left, isWhole) = ("", true);
        foreach (var piece in Pieces.Split(part))
        {
            // With the verb gone "Man 1" goes on with the next one: "and holds a box".
            var isNext = isWhole || Verb.IsMatch(left);
            var more = isNext ? piece : Joint.Replace(piece, " ", 1);
            if (!said.Holds($"{before}{left}{more}"))
            {
                isWhole = false;
                if (left.Length == 0) left = Subject.Match(piece).Value;
            }
            else if (isNext || BeginsWithVerb.IsMatch(more))
            {
                left += more;
            }
        }

        return (left, isWhole);
    }

    /// <summary>Where a sentence ends, or the half of one.</summary>
    [GeneratedRegex(@"(?<=[.!?;])\s+")]
    private static partial Regex Ends { get; }

    /// <summary>"Climbs over it", and not "its gate".</summary>
    [GeneratedRegex(@"\bit\b", Options)]
    private static partial Regex It { get; }

    /// <summary>Before ", and woman 2 leaves", and not before ", and leaves".</summary>
    [GeneratedRegex($$"""
        (?:(?=,)|(?<!,)(?=\s))(?=,?\s+(?:and|but|while|as)\s+(?:{{Somebody}}|(?:an?|the)\s)) | (?=,\s+{{Somebody}})
        """, Options)]
    private static partial Regex OtherSubjects { get; }

    /// <summary>Before " and holds a box" or ", in a cap", and not before "holds a box".</summary>
    [GeneratedRegex(@"(?=,\s) | (?<!,)(?=\s+(?:and|but|while|as|with|where)\s)", Options)]
    private static partial Regex Pieces { get; }

    /// <summary>"And" before what it joins, at the beginning of a piece.</summary>
    [GeneratedRegex(@"^(?:,\s+(?:(?:and|but|while|as)\s+)?|\s+(?:and|but|while|as)\s+)", Options)]
    private static partial Regex Joint { get; }

    /// <summary>"Man 1", and not "the gate", where a piece begins with either.</summary>
    [GeneratedRegex($@"^(?:,?\s+(?:and|but|while|as)\s+|,\s+)?{Somebody}", Options)]
    private static partial Regex Subject { get; }

    /// <summary>"Is at the gate", and not "in a blue dress".</summary>
    [GeneratedRegex("""
        \b(?:is|are|was|were|has|have|seems?|appears?|looks|stands?|sits?|walks?|runs?|waits?|comes?|came|goes|went|
             leaves?|holds?|carries|carry|wears?|moves?|stays?|passes|talks?|sees?|drives?)\b
        """, Options)]
    private static partial Regex Verb { get; }

    /// <summary>" holds a box", and not " a box".</summary>
    [GeneratedRegex(@"^\s+(?:is|are|was|were|has|(?!his\b|its\b)[a-z]+s)\s", Options)]
    private static partial Regex BeginsWithVerb { get; }

    /// <summary>"Get up and look now." and not "she gets up".</summary>
    [GeneratedRegex(@"(?<=^|[.!?;]\s+)(?:please\s+)?get\s+up(?:\s+and\s+look)?(?:\s+now)?\s*(?:[.,!:;]\s*|$)", Options)]
    private static partial Regex GetUp { get; }
}
