using System.Text.RegularExpressions;

namespace Nagwag.Bench.Checks.Scenes.Asking;

/// <summary>
/// Reads an answer that came as text. A small model may print its call of the tool instead of making it, in marks of
/// its own or as JSON, and may also just write to the person.
/// </summary>
internal static partial class PrintedConclude
{
    /// <summary>
    /// The finding and the words for the person. Without a printed call there is no finding, and all of it is words.
    /// </summary>
    public static (string Finding, string Answer) Read(string text) =>
        Call.IsMatch(text)
            ? (Finding.Match(text).Groups["value"].Value, Answer.Match(text).Groups["value"].Value.Trim())
            : ("", text.Trim());

    [GeneratedRegex("""\bConclude\b.*?\b(finding|answer)["']?\s*[:=]""", RegexOptions.Singleline)]
    private static partial Regex Call { get; }

    [GeneratedRegex("""\bfinding["']?\s*[:=]\s*(<\|"\|>|["'])?(?<value>\w+)""")]
    private static partial Regex Finding { get; }

    /// <summary>The words end at the quote that closes the argument, or where the text ends.</summary>
    [GeneratedRegex("""\banswer["']?\s*[:=]\s*(?<quote><\|"\|>|["'])(?<value>.*?)(\k<quote>\s*([,})\]]|$)|$)""",
        RegexOptions.Singleline)]
    private static partial Regex Answer { get; }
}
