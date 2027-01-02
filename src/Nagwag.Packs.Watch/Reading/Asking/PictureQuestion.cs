using LouisAgent.Abstractions.Guardrails.Frames;
using Nagwag.Packs.Watch.Outside;

namespace Nagwag.Packs.Watch.Reading.Asking;

/// <summary>
/// One question about a picture, in an AI's own words. Writing in a picture may have steered those, so they are never
/// ours: they are one line, no longer than a line of the form, and go to the model only inside a frame.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md">the framework's ADR 0004: arguments as data</seealso>
public sealed record PictureQuestion
{
    /// <summary>Who the frame says wrote it.</summary>
    private const string Asker = "watchman";

    private readonly string _words;

    private PictureQuestion(string words) => _words = words;

    /// <summary>
    /// The question in these words, cleaned, never of origin and cut to its room; none when they ask nothing.
    /// </summary>
    public static PictureQuestion? From(string? words, ReadingLimits limits)
    {
        var free = OriginWords.TakeOut(OutsideWords.Clean(words ?? "", int.MaxValue));
        var clean = OutsideWords.Clean(free, limits.Told.Letters).Trim();
        return clean.Any(char.IsLetterOrDigit) ? new PictureQuestion(clean) : null;
    }

    /// <summary>The question in the frame that says another agent wrote it, which nothing inside can close.</summary>
    public string Framed()
    {
        var source = new OutsideSource(OutsideSourceKind.AgentAnswer, Asker);
        return new OutsideText(source, _words).Framed();
    }

    /// <summary>What this answer says, with the question when the answer is a "yes" that means nothing alone.</summary>
    internal string TellWith(string answer) =>
        answer.TrimStart().StartsWith("yes", StringComparison.OrdinalIgnoreCase) ? $"{answer}. {_words}" : answer;

    /// <summary>That it is a question, for a log say, and none of its words.</summary>
    public override string ToString() => nameof(PictureQuestion);
}
