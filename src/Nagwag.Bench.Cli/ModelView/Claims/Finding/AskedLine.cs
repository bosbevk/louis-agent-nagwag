using System.Text.RegularExpressions;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Notes;

namespace Nagwag.Bench.Cli.ModelView.Claims.Finding;

/// <summary>
/// The line the person typed, read for what it asks: who is there now, how the Eye is, or what was earlier, and then
/// with which words. It knows plain English alone, and a line it doesn't know asks for nothing.
/// </summary>
/// <param name="Line">The line, without the notes that go before it.</param>
internal sealed partial record AskedLine(string Line)
{
    /// <summary>What stands between our notes and the person's own line.</summary>
    private static readonly string Before = MessageText.Format(ToldNoteText.TheirLine, new TheirLineHoles(""));

    /// <summary>Words of a question that say nothing of what was seen.</summary>
    private static readonly HashSet<string> Empty = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "about", "again", "all", "an", "and", "any", "anybody", "anyone", "are", "at", "be", "been", "can", "come",
        "could", "came", "did", "do", "earlier", "every", "find", "for", "foto", "fotos", "from", "get", "give", "got",
        "had", "has", "have", "here", "i", "image", "images", "in", "is", "it", "kept", "look", "me", "my", "now", "of",
        "ok", "okay", "on", "one", "open", "or", "other", "pic", "pics", "picture", "pictures", "photo", "photos",
        "please", "saw", "see", "seen", "show", "some", "somebody", "someone", "that", "the", "them", "then", "there",
        "these", "they", "those", "to", "took", "us", "want", "was", "we", "were", "what", "when", "where", "which",
        "who", "whole", "with", "you", "your"
    };

    /// <summary>The line in this message of the person's, which may hold notes of ours before it.</summary>
    public static AskedLine In(string message)
    {
        var at = message.LastIndexOf(Before, StringComparison.Ordinal);
        return new AskedLine(at < 0 ? message : message[(at + Before.Length)..]);
    }

    /// <summary>What only a tool can tell them; none when it asks for nothing of that kind.</summary>
    public ClaimKind? Wants
    {
        get
        {
            if ((WantsPhotos && Several.IsMatch(Line)) || Visitors.IsMatch(Line)) return ClaimKind.Record;
            if (Health.IsMatch(Line)) return ClaimKind.Health;
            return Now.IsMatch(Line) && !IsOfEarlier && !Look.IsMatch(Line) ? ClaimKind.Now : null;
        }
    }

    /// <summary>Whether photos are asked for that can be looked for, by words or by a day.</summary>
    public bool WantsPhotos => IsOfPhotos && (Words.Length > 0 || Day.Length > 0);

    /// <summary>Whether it asks for photos, and not for a new one or for what is on one.</summary>
    public bool IsOfPhotos => Photos.IsMatch(Line) && !NotOfKept.IsMatch(Line);

    /// <summary>Whether it asks of what was before now.</summary>
    public bool IsOfEarlier => Earlier.IsMatch(Line);

    /// <summary>The day it names, as the look-up takes it; empty for none.</summary>
    public string Day => Days.Match(Line).Value.ToLowerInvariant();

    /// <summary>What was seen by its own words, in one entry; empty when it only asks who or what there was.</summary>
    public string Words => string.Join(' ', Word.Matches(Days.Replace(Line, " ")).Select(word => word.Value)
        .Where(word => !Empty.Contains(word)));

    [GeneratedRegex(@"\b(?:pics?|pictures?|photos?|images?|foto'?s?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Photos { get; }

    [GeneratedRegex(@"\b(?:pics|pictures|photos|images|foto'?s)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Several { get; }

    [GeneratedRegex(
        @"\btake\b|\b(?:in|on|about)\s+(?:the|this|that|it|your)\s+(?:\w+\s+)?(?:pic|picture|photo|image)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NotOfKept { get; }

    /// <summary>"What happened today?", "who was here?" and "did anybody come by?".</summary>
    [GeneratedRegex(
        @"\b(?:what|anything)\b.*\bhappened\b|\bwho(?:'s| has)?\s+(?:all\s+)?(?:was|were|came|been|did you see)\b|" +
        @"\b(?:was|were|did|has)\s+(?:there\s+)?(?:anybody|anyone|somebody|someone|anything)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Visitors { get; }

    /// <summary>How it is, asked of the Eye or of the watchman it is.</summary>
    [GeneratedRegex(
        @"\bhow\s+(?:are you|are things with you|(?:is|'s) (?:the|your) (?:eye|camera))\b|" +
        @"\bhow\s+(?:warm|hot|cold) (?:is|are)\b|" +
        @"\b(?:camera|eye|radar|sensors?|you|it)\b.*\b(?:hot|warm|cold|broken|overheat\w*|working)\b|" +
        @"\bare you (?:ok(?:ay)?|all right|alright|well|fine)\b|\b(?:temperature|health)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Health { get; }

    [GeneratedRegex(
        @"\b(?:is|are)\s+(?:there\s+)?(?:any|some)(?:body|one|thing)\b|" +
        @"\b(?:any|some)(?:body|one)\s+(?:is\s+)?(?:there|here|outside|around|now)\b|" +
        @"\bwho(?:'s| is) (?:there|outside)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Now { get; }

    /// <summary>A question for the camera, which the sensors don't answer.</summary>
    [GeneratedRegex(@"\b(?:see|look|view|pics?|pictures?|photos?|images?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Look { get; }

    [GeneratedRegex(
        @"\b(?:today|tonight|yesterday|last|earlier|before|ago|this\s+(?:morning|afternoon|evening|week)|was|were|" +
        @"did|came|been|happened|saw|seen|history|events?|records?|\d{1,2}:\d{2})\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Earlier { get; }

    [GeneratedRegex(
        @"\b(?:last night|yesterday(?: evening| night)?|today|tonight|this (?:morning|afternoon|evening|week)|" +
        @"(?:last )?(?:mon|tues|wednes|thurs|fri|satur|sun)day|\d{4}-\d{2}-\d{2})\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Days { get; }

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Word { get; }
}
