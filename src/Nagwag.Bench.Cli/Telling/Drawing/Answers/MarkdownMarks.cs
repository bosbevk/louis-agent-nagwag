using System.Text;
using System.Text.RegularExpressions;

namespace Nagwag.Bench.Cli.Telling.Drawing.Answers;

/// <summary>
/// The marks an AI puts in for bold words, headings and code. The chat shows plain text, so there they are only in the
/// way.
/// </summary>
internal static partial class MarkdownMarks
{
    /// <summary>
    /// The word without them. Stars or lines with no word stay, as do those inside one, such as in a file's name.
    /// </summary>
    public static string TakeOut(string word) =>
        word.All(letter => letter is '*' or '_') ? word : RoundWords().Replace(word, "");

    /// <summary>
    /// Empties the first word of a line when it is only a mark: of a heading, of a block of code or of a line across.
    /// It tells whether it was one.
    /// </summary>
    public static bool TakeOffLine(StringBuilder word)
    {
        if (!AtLineStart().IsMatch(word.ToString())) return false;

        word.Clear();
        return true;
    }

    [GeneratedRegex(@"\*{2,}|`+|(?<![\w*])[*_]+(?=\S)|(?<=\S)[*_]+(?![\w*])")]
    private static partial Regex RoundWords();

    [GeneratedRegex(@"^(?:#{1,6}|```\S*|-{3,}|\*{3,}|_{3,})$")]
    private static partial Regex AtLineStart();
}
