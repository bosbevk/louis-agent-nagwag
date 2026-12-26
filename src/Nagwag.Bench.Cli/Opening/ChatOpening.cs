using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Opening;

/// <summary>
/// All that the program says before the first question: which Eye the chat is with, and whether a picture may go to
/// Claude.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public static class ChatOpening
{
    /// <summary>The words for the Eye this read is of. That no picture goes anywhere is usual, so isn't said.</summary>
    public static string Describe(HealthRead opening, bool picturesGoToClaude)
    {
        var eye = OpeningLine.Of(opening);
        return picturesGoToClaude ? $"{eye}\n{MessageText.Format(BenchUserText.PicturesGoToClaude)}" : eye;
    }
}
