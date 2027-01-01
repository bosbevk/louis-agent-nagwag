using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.ModelView.Claims.Finding;

namespace Nagwag.Bench.Cli.ModelView.Claims.Words;

/// <summary>
/// The words of one answer, which go on a whole sentence at a time until one claims what no tool told.
/// </summary>
/// <param name="findClaim">What a sentence claims; none when it may go on.</param>
/// <param name="trim">What is left of a sentence that goes on; empty for nothing.</param>
internal sealed partial class HeldWords(Func<string, ClaimKind?> findClaim, Func<string, string> trim)
{
    private string _pending = "";

    /// <summary>What a sentence claimed. No words go on from there.</summary>
    public ClaimKind? Claim { get; private set; }

    /// <summary>All the words that went on.</summary>
    public string Passed { get; private set; } = "";

    /// <summary>What can go on of this piece. A call goes on behind the words before it.</summary>
    public IEnumerable<AIContent> Take(AIContent piece)
    {
        if (piece is FunctionCallContent) return [.. ToContent(TakeRest()), piece];
        // Such as what the answer cost, which says nothing of whether the sentence is whole.
        if (piece is not TextContent words) return [piece];

        _pending += words.Text;
        var whole = SentenceEnd.Matches(_pending) is { Count: > 0 } ends ? ends[^1].Index + ends[^1].Length : 0;
        var done = _pending[..whole];
        _pending = _pending[whole..];
        return ToContent(PassOn(done));
    }

    /// <summary>What can go on of the words without an end, which is the last sentence.</summary>
    public string TakeRest()
    {
        var rest = _pending;
        _pending = "";
        return PassOn(rest);
    }

    /// <summary>These words as a piece of an answer; nothing for none.</summary>
    public static IEnumerable<AIContent> ToContent(string words) =>
        words.Length == 0 ? [] : [new TextContent(words)];

    /// <summary>These words by sentence, each with the blanks behind it.</summary>
    public static IEnumerable<string> Split(string words) => SentenceEnd.Split(words);

    private string PassOn(string words)
    {
        var passed = "";
        foreach (var sentence in Split(words))
        {
            Claim ??= findClaim(sentence);
            if (Claim is not null) break;
            passed += trim(sentence);
        }

        Passed += passed;
        return passed;
    }

    /// <summary>The place behind a sentence and its blanks. A point within a number is none.</summary>
    [GeneratedRegex(@"(?<=[.!?]\s+|\n)(?=\S)")]
    private static partial Regex SentenceEnd { get; }
}
