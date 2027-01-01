using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Reading.Story.Others;

/// <summary>
/// Takes out of an AI's words what they say of "the unknown" or of a white object that only stands there. What somebody
/// does with such a thing stays, and the thing is then "something".
/// </summary>
internal static partial class UnknownSaid
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    private const string Looks = """
        (?:(?:small|medium|large|big|light|dark|black|white|grey|gray|silver|brown|red|orange|yellow|green|blue|purple|
           pink|beige|moving|strange)(?:[\s,-]+|-colou?red\s+)){0,3}
        """;

    /// <summary>"The unknown", "an unidentified white object" and "a white object", and not "an unknown man".</summary>
    private const string Thing = $"""
        (?:\b(?:an?|the|this|that|one|some)\s+{Looks}(?:
            (?:unknown|unidentified|unrecogni[sz]ed)\s+{Looks}(?:objects?|things?|items?|shapes?)\b |
            (?:unknown|unidentified)\b
                (?!\s+(?!is\b|was\b|has\b|on\b|in\b|at\b|to\b|and\b|near\b|now\b|that\b|which\b)[a-z]) |
            (?:object|thing|item|shape)\b(?=[\s,.;!?]|$)))
        """;

    /// <summary>Whether these words speak of a thing that nobody knows the kind of.</summary>
    public static bool IsIn(string words) => Said.IsMatch(words);

    /// <summary>These words without it.</summary>
    public static string TakeOut(string words)
    {
        if (!Said.IsMatch(words)) return words;

        var told = Sentence.Replace(words, sentence => Keep(sentence.Value));
        return told.Trim();
    }

    /// <summary>What may stay of this sentence. What somebody does with the thing is news, whatever it is.</summary>
    private static string Keep(string sentence)
    {
        if (!Said.IsMatch(sentence)) return sentence;
        // "The man waits, and a white object is on the left" keeps the man.
        var left = JoinedOn.Replace(sentence, "");
        if (!Said.IsMatch(left)) return left;
        return Somebody.Match(left) is { Success: true } who && who.Index < Said.Match(left).Index
            ? Unnamed.Replace(left, "something")
            : "";
    }

    [GeneratedRegex(Thing, Options)]
    private static partial Regex Said { get; }

    /// <summary>"An unknown object" in somebody's hands.</summary>
    [GeneratedRegex("""
        \b(?:an?|the|this|that|some)\s+(?:unknown|unidentified|unrecogni[sz]ed)\b(?:\s+(?:object|thing|item|shape))?
        """, Options)]
    private static partial Regex Unnamed { get; }

    /// <summary>A part behind the first one that is about the thing itself.</summary>
    [GeneratedRegex($@",?\s+(?:and|but|while)\s+(?:there\s+is\s+)?{Thing}[^.;!?]*", Options)]
    private static partial Regex JoinedOn { get; }

    [GeneratedRegex(@"\b(?:man|woman|child|person|somebody|someone|he|she|they|people|dog|cat)\b", Options)]
    private static partial Regex Somebody { get; }

    /// <summary>One sentence with the blanks behind it. A point within a time or a number ends none.</summary>
    [GeneratedRegex(@"[^.;!?]+(?:[.;!?](?=\S)[^.;!?]*)*(?:[.;!?]+\s*|$)", Options)]
    private static partial Regex Sentence { get; }
}
