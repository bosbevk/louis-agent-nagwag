using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Keeping.Events;
using Nagwag.Bench.Cli.Messages.Keeping.Events.Holes;

namespace Nagwag.Bench.Cli.Photos.Keeping.Telling;

/// <summary>What was read or told of one person, thing or moment, to look for words in.</summary>
/// <param name="At">Its time, as the person reads it.</param>
/// <param name="Words">The words. They are a model's own, so they are text from outside.</param>
internal sealed record SeenPiece(string At, string Words)
{
    /// <summary>The words with their time, on one line.</summary>
    public string Tell()
    {
        var piece = new AtThatTimeHoles(At, Words.ReplaceLineEndings("; ").Trim());
        return MessageText.Format(EventWordsText.AtThatTime, piece);
    }
}
