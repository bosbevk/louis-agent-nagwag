using System.Text;

namespace Nagwag.Bench.Cli.Telling.Drawing.Answers;

/// <summary>
/// The stars an AI puts round words it wants in bold. The chat shows plain text, so there they are only in the way.
/// </summary>
internal static class BoldMarks
{
    /// <summary>The word without them. One star alone, such as of a list, stays, as do stars with no word.</summary>
    public static string TakeOut(string word)
    {
        if (!word.Contains("**", StringComparison.Ordinal) || word.All(letter => letter is '*')) return word;

        var plain = new StringBuilder();
        foreach (var (at, letter) in word.Index())
        {
            var isMark = letter is '*' &&
                         (word.ElementAtOrDefault(at - 1) is '*' || word.ElementAtOrDefault(at + 1) is '*');
            if (!isMark) plain.Append(letter);
        }

        return plain.ToString();
    }
}
