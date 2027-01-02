using System.Text.RegularExpressions;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Notes;
using Nagwag.Bench.Cli.Messages.ModelView;
using Nagwag.Bench.Cli.ModelView.Claims.Finding;

namespace Nagwag.Bench.Cli.ModelView.Claims.Words;

/// <summary>
/// Takes out of an answer what its tools never told: that somebody or nobody is there, when only the sensors were read,
/// that nobody is when a photo just showed somebody, and how many more photos there are, which the program tells.
/// </summary>
internal static partial class TrimmedWords
{
    /// <summary>What is left of this sentence; empty when none of it may be said.</summary>
    public static string Trim(string sentence, ChatTurn turn)
    {
        if (turn.HasShownKept && IsWrongOfPhotos(sentence, turn)) return "";
        // Who is there, or was, has its answer from the program, which asks nothing back.
        if (turn.IsAnsweredByUs && sentence.TrimEnd().EndsWith('?')) return "";
        // The program said so as they asked. By now it may be otherwise, so the model doesn't say it again.
        if (turn.IsYesSaid && (Yes.IsMatch(sentence) || NowClaims.SaysWhoIsThere(sentence))) return "";
        // Somebody was there a moment ago, so "no" is wrong, and "yes" rests on more than the sensors.
        if (turn.SeenNow.Length > 0) return NowClaims.Denies(sentence) || LastSaw.IsMatch(sentence) ? "" : sentence;
        // The program says who was there last, from a newer photo than any look the AI knows of.
        if (turn.SeenBefore.Length > 0 && LastSaw.IsMatch(sentence)) return "";
        if (!turn.KnowsSensorsAlone) return sentence;
        if (NowClaims.SaysWhoIsThere(sentence)) return "";

        // The sensors can't tell if it is anybody, so yes and no are both too much.
        var left = YesOrNo.Replace(sentence, "");
        return left.Length == sentence.Length ? sentence : $"{char.ToUpperInvariant(left[0])}{left[1..]}";
    }

    /// <summary>
    /// Whether it says what the program says itself, or what can't be so: that these are all, or that there are none,
    /// while more fit than the screen was given.
    /// </summary>
    private static bool IsWrongOfPhotos(string sentence, ChatTurn turn) =>
        MorePhotos.IsMatch(sentence) || NameADay.IsMatch(sentence) ||
        (OwedWords.HasMore(turn) && AllPhotos.IsMatch(sentence)) ||
        ((OwedWords.HasMore(turn) || OwedWords.HasOtherNames(turn)) && NoPhotos.IsMatch(sentence));

    /// <summary>
    /// The first sentence of an answer to who is there, with the yes and who it is before it
    /// unless it says yes, or who was there last.
    /// </summary>
    public static string PutYesFirst(string sentence, ChatTurn turn)
    {
        if (Yes.IsMatch(sentence) || string.IsNullOrWhiteSpace(sentence)) return sentence;
        if (turn.SeenNow.Length == 0)
            return turn.SeenBefore.Length == 0 ? sentence : $"{turn.SeenBefore} {sentence}";

        var seen = new SeenNowHoles(turn.SeenNow);
        return $"{MessageText.Format(NowText.YesSeen, seen)} {sentence}";
    }

    [GeneratedRegex(@"^yes\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Yes { get; }

    /// <summary>"I last saw her at 13:12", which the program's own sentence says already.</summary>
    [GeneratedRegex(@"\blast saw\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LastSaw { get; }

    [GeneratedRegex(@"^(?:yes|no)[,.]?\s+(?=\w)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex YesOrNo { get; }

    [GeneratedRegex(@"\b(?:more|other)\s+(?:\w+\s+)?(?:photos?|pictures?|pics?|images?|moments?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MorePhotos { get; }

    /// <summary>The program's own offer, which the AI copies from an answer before.</summary>
    [GeneratedRegex(@"^name a day or a time\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NameADay { get; }

    /// <summary>"I have shown you all the pictures", and not "all of them are from last night".</summary>
    [GeneratedRegex(@"\ball\s+(?:of\s+)?(?:the\s+)?(?:\w+\s+)?(?:photos|pictures|pics|images)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AllPhotos { get; }

    /// <summary>"There are no pictures of him", and not "two photos were not read in full".</summary>
    [GeneratedRegex(@"\b(?:there (?:are|were)|I (?:have|found)) no\b|\bfound nobody\b|\b(?:not|n't) find\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NoPhotos { get; }
}
