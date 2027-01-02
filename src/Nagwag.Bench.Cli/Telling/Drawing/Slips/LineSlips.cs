using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Nagwag.Bench.Cli.Telling.Drawing.Slips;

/// <summary>
/// The slips the framework is given in place of our texts, each with the text it stands for until it is shown.
/// </summary>
internal sealed partial class LineSlips
{
    /// <summary>What the framework writes before a slip, with its colour.</summary>
    private const string Accent = "\e[36m", Mark = "* ", EndOfColour = "\e[0m";

    private readonly ConcurrentDictionary<string, ChatText> _waiting = new();

    /// <summary>What a slip's row can begin with, the longest first.</summary>
    private static string[] Beginnings { get; } = [$"{Accent}{Mark}{EndOfColour}", $"{Accent}{Mark}", Accent];

    /// <summary>Gives the framework a slip for this text; none comes back once the chat has closed.</summary>
    /// <param name="text">The text.</param>
    /// <param name="give">The framework's place, which takes a line and gives back what replaces it.</param>
    public Func<ChatText, bool>? Give(ChatText text, Func<string, Func<string, bool>?> give)
    {
        var slip = Keep(text);
        if (give(slip) is not { } replace)
        {
            _waiting.TryRemove(slip, out _);
            return null;
        }

        return next =>
        {
            // A new slip each time, so which text is shown is settled with whether there was still time to change it.
            var newer = Keep(next);
            var isReplaced = replace(newer);
            _waiting.TryRemove(isReplaced ? slip : newer, out _);
            if (isReplaced) slip = newer;
            return isReplaced;
        };
    }

    /// <summary>Finds each slip of ours that is written here, with where its row stands and its text.</summary>
    public IEnumerable<(Range Row, ChatText Text)> TakeFrom(string written)
    {
        foreach (Match row in SlipRow().Matches(written))
            if (_waiting.TryRemove(row.Groups["slip"].Value, out var text))
                yield return (row.Index..(row.Index + row.Length), text);
    }

    /// <summary>How many letters at the end of this may be the beginning of a slip's row.</summary>
    public static int CountBegun(string written) =>
        Beginnings.FirstOrDefault(start => written.EndsWith(start, StringComparison.Ordinal))?.Length ?? 0;

    private string Keep(ChatText text)
    {
        // By chance, and not in a row, so no words of a model's can name a text that waits.
        var slip = string.Create(CultureInfo.InvariantCulture, $"~{Random.Shared.Next(0x1000000):x6}~");
        return _waiting.TryAdd(slip, text) ? slip : Keep(text);
    }

    /// <summary>
    /// The row the framework writes for a slip: "* ~0a1b2c~" and its line break, with a colour around the star or
    /// none, but not "* milk".
    /// </summary>
    [GeneratedRegex(@"(\x1b\[36m)?\* (\x1b\[0m)?(?<slip>~[0-9a-f]{6}~)\r?\n", RegexOptions.NonBacktracking)]
    private static partial Regex SlipRow();
}
