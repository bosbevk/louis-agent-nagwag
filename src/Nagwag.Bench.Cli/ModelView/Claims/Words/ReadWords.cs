using System.Text.RegularExpressions;

namespace Nagwag.Bench.Cli.ModelView.Claims.Words;

/// <summary>
/// What the person read already of the answer to their line, before a tool was called. A model often begins its answer
/// again after that, and this knows the sentences it gives a second time.
/// </summary>
/// <param name="said">The words that went on before the call.</param>
internal sealed partial class ReadWords(string said)
{
    private readonly HashSet<string> _sentences = [.. HeldWords.Split(said).Select(PutPlain)];

    /// <summary>Whether they read this sentence, whatever stood between its words.</summary>
    public bool Has(string sentence) => PutPlain(sentence) is { Length: > 0 } plain && _sentences.Contains(plain);

    /// <summary>The words alone, in their order. "I'm" and "I’m" are the same.</summary>
    private static string PutPlain(string sentence) =>
        string.Join(' ', Word.Matches(sentence).Select(word => word.Value.Replace('’', '\''))).ToLowerInvariant();

    /// <summary>A word or a number, such as "can't", "-18", "2.5" and "07:29".</summary>
    [GeneratedRegex(@"(?:-(?=\d))?[\p{L}\p{N}]+(?:['’:.,][\p{L}\p{N}]+)*")]
    private static partial Regex Word { get; }
}
