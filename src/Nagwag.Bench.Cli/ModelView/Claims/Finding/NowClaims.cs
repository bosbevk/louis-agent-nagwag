using System.Text.RegularExpressions;

namespace Nagwag.Bench.Cli.ModelView.Claims.Finding;

/// <summary>
/// Finds the sentences that say how it is at the Eye now: what a sensor notices, how far off somebody is, or who is
/// there. A question, an offer to look and what was so at another time are none.
/// </summary>
/// <remarks>In doubt a sentence is one: a read of the sensors too many is better than a made-up answer.</remarks>
internal static partial class NowClaims
{
    /// <summary>Whether this sentence says so.</summary>
    /// <param name="sentence">The AI's sentence.</param>
    /// <param name="hasLookedUp">
    /// Whether a tool answered in this turn, such as the record. Then "a man is at the gate" may be of that.
    /// </param>
    public static bool IsIn(string sentence, bool hasLookedUp)
    {
        if (IsOfSensors(sentence)) return true;

        var said = TakeClaim(sentence);
        return (Who.IsMatch(said) && AtPresent.IsMatch(said)) ||
               (!hasLookedUp && !Clock.IsMatch(said) && IsThere.IsMatch(said));
    }

    /// <summary>Whether it says what a sensor notices or how far off somebody is, which no photo tells.</summary>
    public static bool IsOfSensors(string sentence) =>
        TakeClaim(sentence) is var said && (SensorSays.IsMatch(said) || Away.IsMatch(said));

    /// <summary>Whether this sentence says that it isn't so, or that nobody is there.</summary>
    public static bool Denies(string sentence) =>
        No.IsMatch(sentence.Trim()) || (SaysWhoIsThere(sentence) && Nobody.IsMatch(sentence));

    /// <summary>What the sentence claims, without a question in it; empty for an offer to look.</summary>
    private static string TakeClaim(string sentence)
    {
        var said = Whenever.Replace(Question.Replace(sentence.Trim(), ""), "");
        return Offer.IsMatch(said) ? "" : said;
    }

    /// <summary>Whether this sentence says that somebody or nobody is there, with no time it is of.</summary>
    public static bool SaysWhoIsThere(string sentence) =>
        Question.Replace(sentence.Trim(), "") is { Length: > 0 } said && !Clock.IsMatch(said) && IsThere.IsMatch(said);

    /// <summary>A question to the person, also behind something that is said.</summary>
    [GeneratedRegex(@"(?:\b(?:do|would|shall|should|can|could|may)\s+(?:you|I)\b[^?]*|^[^,;]*)\?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Question { get; }

    /// <summary>"I can check the sensors now", and not "I can see a man now".</summary>
    [GeneratedRegex(
        @"^(?:I(?:'ll| will| can| could| need to| have to)|let me)\s+(?!see|tell|hear|detect|notice|not\b)[^,;]*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Offer { get; }

    /// <summary>
    /// "When a sensor notices something", which is how the Eye works and no reading, up to where the sentence goes on.
    /// </summary>
    [GeneratedRegex(
        @"\b(?:when(?:ever)?|if|once|until|as soon as|(?:every|each) time)\s+" +
        @"(?:(?:a|an|any|one|of|the|my|its|your|either|motion|heat)\s+){0,3}(?:radar|sensors?)\b" +
        @"(?:\s+(?:and|or)\s+(?:(?:a|the|my|its|your|motion|heat)\s+){0,2}(?:radar|sensors?)\b)?" +
        @"(?:(?!\b(?:and|but|so)\b)[^,;])*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Whenever { get; }

    [GeneratedRegex(@"\b(?:radar|sensors?)\b.*\b(?:notices?|detects?|senses?|sees?|picks?|reports?|shows?|finds?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SensorSays { get; }

    /// <summary>A distance, unless it is of something that was.</summary>
    [GeneratedRegex(@"^(?!.*\b(?:was|were)\b).*\b(?:m|met(?:re|er)s?)\s+away\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Away { get; }

    [GeneratedRegex(
        @"\b(?:nobody|no[ -]one|any(?:body|one)|some(?:body|one)|person|people|m[ae]n|wom[ae]n|child(?:ren)?|" +
        @"movement|warmth|radar|sensors?)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Who { get; }

    [GeneratedRegex(@"\b(?:now|at the moment|currently|at present)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AtPresent { get; }

    /// <summary>
    /// "Nobody is there", "there's a man" and "I don't see anybody", and not "the man is gone, he went to the left".
    /// </summary>
    [GeneratedRegex(
        @"\b(?:nobody|no one|some(?:body|one)|(?:man|woman|person|child)(?: \d+)?) is\b" +
        @"(?! gone,? (?:and )?(?:(?:he|she|they) )?went\b)|" +
        @"\bthere(?:'s| is| are| isn't| aren't)\s+(?:not\s+)?(?:nobody|no one|any(?:body|one)|some(?:body|one)|" +
        @"(?:\w+ )?(?:man|woman|person|child|people))\b|" +
        @"\bI\s+(?:can |can't |cannot |don't |do not )?see\s+(?:nobody|no one|any(?:body|one)|some(?:body|one)|" +
        @"(?:\w+ )?(?:man|woman|person|child|people))\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IsThere { get; }

    [GeneratedRegex(@"^no(?:\W|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex No { get; }

    [GeneratedRegex(@"\b(?:nobody|no one|not)\b|n't\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Nobody { get; }

    /// <summary>A time of day, which what is told of the record has.</summary>
    [GeneratedRegex(@"\d{1,2}:\d{2}")]
    private static partial Regex Clock { get; }
}
