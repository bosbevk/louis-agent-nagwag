using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LouisAgent.Abstractions.Messages;

namespace Nagwag.Bench.Cli.Telling.Drawing;

/// <summary>
/// Sets a text of the chat's own in rows: the one place that decides in which column a row begins, where it breaks and
/// what is in which colour. A row breaks between two words and goes on under the words it belongs to.
/// </summary>
/// <param name="colours">The colours, or none on a screen without them.</param>
internal sealed partial class ChatRows(ChatColours colours)
{
    /// <summary>Under this many cells a helper's words go on under its name, or few would fit in a row.</summary>
    private const int NarrowWindow = 60;

    /// <summary>How wide a helper's name is with the room after it, so what was found is one column.</summary>
    public const int NameWidth = 16;

    /// <summary>Where a helper's name begins in its line, after its sign.</summary>
    private const int NameAt = 2;

    /// <summary>Where what a helper found begins in its line.</summary>
    private const int WordsAt = NameAt + NameWidth;

    /// <summary>The fewest cells a row's words get, however narrow the window.</summary>
    private const int FewestCells = 8;

    /// <summary>Where the wide letters begin, such as Chinese ones and most pictures, which take two cells.</summary>
    private const int FirstWideLetter = 0x2E80;

    private const string Indent = "  ";

    /// <summary>
    /// The rows of this text, each with its line break. One that begins with a time has an empty row above it.
    /// </summary>
    /// <param name="text">The text. Whatever in it could drive a terminal is written as a code.</param>
    /// <param name="width">How many cells the window has now; none when it goes to a file, where no row breaks.</param>
    public string Draw(ChatText text, int? width)
    {
        var drawn = new StringBuilder();
        foreach (var line in VisibleText.EscapeLines(text.Words.TrimEnd('\r', '\n')))
        {
            var row = Read(line, text, isFile: width is null);
            if (row.IsTimed && drawn.Length == 0) drawn.Append(Environment.NewLine);
            drawn.Append(row.Start);
            Break(drawn, row, width);
        }

        return drawn.ToString();
    }

    /// <summary>
    /// These lines broken between two words for a window this wide, for what the framework prints as it comes: each
    /// begins at the edge and goes on a little further in.
    /// </summary>
    public static string Fit(string lines, int? width)
    {
        var cells = Math.Max(width - 1 ?? int.MaxValue, FewestCells);
        var fitted = lines.Split('\n').SelectMany(line => Wrap(line, cells, Math.Max(cells - Indent.Length, 1))
            .Select((row, index) => index == 0 ? row : $"{Indent}{row}"));
        return string.Join('\n', fitted);
    }

    /// <summary>
    /// Tells the kinds of rows apart. A file gets signs that every encoding has, since a question mark in their place
    /// would look like a doubt.
    /// </summary>
    private Row Read(string line, ChatText text, bool isFile)
    {
        // What a helper found: its sign and a space, its name in one width, and its words.
        if (line.Length > WordsAt && line[0] is '├' or '└')
        {
            var sign = colours.Put($"{Indent}{(isFile ? "- " : line[..NameAt])}", ChatColours.Quiet);
            var name = colours.Put(line[NameAt..WordsAt], ChatColours.Helper);
            return new Row($"{sign}{name}", Indent.Length + WordsAt, line[WordsAt..], ChatColours.Found)
            {
                IsHelper = true
            };
        }

        var ink = text.Voice switch
        {
            ChatVoice.Sensor => ChatColours.Quiet,
            ChatVoice.Unsure or ChatVoice.Wrong => ChatColours.Unsure,
            _ => ChatColours.Said
        };
        // A sensor's line ends without a full stop, as a photo's finding may follow it.
        if (text.Voice is ChatVoice.Sensor) line = line.TrimEnd('.');
        if (text.Hangs || TimedRow().Match(line) is not { Success: true } timed)
        {
            // The time above it stands between its sign and the room before the words.
            var column = text is { Hangs: true, Under: { } above } ? NameAt + above.Length + Indent.Length : NameAt;
            return new Row(new string(' ', column), column, line, ink);
        }

        var isWrong = text.Voice is ChatVoice.Wrong;
        var mark = (isWrong, isFile) switch
        {
            (true, _) => '!',
            (_, true) => '*',
            _ => '●'
        };
        var time = $"{mark} {timed.Groups["time"].Value}{Indent}";
        var start = colours.Put(time, isWrong ? ChatColours.WrongTime : ChatColours.Time);
        return new Row(start, time.Length, timed.Groups["words"].Value, ink) { IsTimed = true };
    }

    /// <summary>Writes the words, over as many rows as the window needs.</summary>
    private void Break(StringBuilder drawn, Row row, int? width)
    {
        // The last cell stays free, since some terminals begin a row of their own once it is filled.
        var cells = width - 1 ?? int.MaxValue;
        var further = row.IsHelper && width < NarrowWindow ? Indent.Length + NameAt : row.Column;
        var (room, first) = (Math.Max(cells - row.Column, FewestCells), true);
        foreach (var words in Wrap(row.Words, room, Math.Max(cells - further, FewestCells)))
        {
            if (!first) drawn.Append(' ', further);
            first = false;
            drawn.Append(colours.Put(words, row.Colour)).Append(Environment.NewLine);
        }
    }

    /// <summary>The words in rows of this many cells. Only a word longer than a whole row is cut.</summary>
    private static IEnumerable<string> Wrap(string words, int firstRoom, int room)
    {
        var (row, used, left) = (new StringBuilder(), 0, firstRoom);
        foreach (var word in words.Split(' '))
        {
            var cells = CountCells(word);
            if (used > 0 && used + 1 + cells > left)
            {
                yield return row.ToString();
                (used, left) = (0, room);
                row.Clear();
            }

            if (used > 0) (_, used) = (row.Append(' '), used + 1);
            foreach (var letter in Letters(word))
            {
                var needed = CountCells(letter);
                if (used > 0 && used + needed > left)
                {
                    yield return row.ToString();
                    (used, left) = (0, room);
                    row.Clear();
                }

                row.Append(letter);
                used += needed;
            }
        }

        yield return row.ToString();
    }

    /// <summary>Each letter with the marks that belong on it.</summary>
    public static IEnumerable<string> Letters(string word)
    {
        for (var letters = StringInfo.GetTextElementEnumerator(word); letters.MoveNext();)
            yield return letters.GetTextElement();
    }

    /// <summary>How many cells of the window this takes.</summary>
    public static int CountCells(string word) =>
        Letters(word).Sum(letter => char.ConvertToUtf32(letter, 0) >= FirstWideLetter ? 2 : 1);

    /// <summary>
    /// A line that begins with its time: "21:05:11 The radar noticed something." and "31 December 21:05  I can see
    /// again.", but not "At 21:05 it was quiet."
    /// </summary>
    [GeneratedRegex(
        @"^(?<time>(\d{1,2} \p{L}+ )?\d\d:\d\d(:\d\d)?( to (\d{1,2} \p{L}+ )?\d\d:\d\d(:\d\d)?)?)( +(?<words>.*))?$",
        RegexOptions.NonBacktracking)]
    private static partial Regex TimedRow();

    /// <summary>One line of a text: what stands before its words, the column they begin in, and their colour.</summary>
    private sealed record Row(string Start, int Column, string Words, string Colour)
    {
        public bool IsTimed { get; init; }
        public bool IsHelper { get; init; }
    }
}
