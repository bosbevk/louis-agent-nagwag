using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Nagwag.Bench.Cli.Telling.Drawing;

/// <summary>
/// The way to the screen that draws the chat's own lines as the approved picture has them. All else that is written
/// goes through as it is, but for the colour of "You:".
/// </summary>
/// <remarks>
/// Decorator (Gang of Four). The framework gives such a line a star, one indent and none of our colours, and it alone
/// knows when there is room for one beside what a person types. So it is given a slip in place of the text, and where
/// the slip reaches the screen the text is drawn.
/// </remarks>
/// <param name="screen">Where it writes.</param>
/// <param name="hasColour">Whether the screen shows colour.</param>
/// <param name="findWidth">How many cells the window has now; none when it goes to a file.</param>
internal sealed partial class ChatPainter(TextWriter screen, bool hasColour, Func<int?> findWidth) : TextWriter
{
    /// <summary>The framework's mark before a program's line.</summary>
    private const string Mark = "* ";

    /// <summary>What the framework asks a person with.</summary>
    private const string You = "You: ";

    /// <summary>The colour the framework gives both of these.</summary>
    private const string Accent = "\e[36m";

    private const string EndOfColour = "\e[0m";

    /// <summary>One row up, and everything from there on cleared.</summary>
    private const string BackOverRoom = "\e[1A\r\e[0J";

    /// <summary>Narrower than this the framework could cut a slip in two, and nobody would find it.</summary>
    private const int NarrowestWindow = 16;

    private readonly Lock _gate = new();
    private readonly ConcurrentDictionary<string, ChatText> _waiting = new();
    private readonly ChatRows _rows = new(new ChatColours(hasColour));

    /// <summary>What was written of the framework's mark, until what follows says whose it is.</summary>
    private string _held = "";

    /// <summary>Whether rows of ours stand last on the screen.</summary>
    private bool _isUnderRows;

    /// <summary>Whether an empty row of ours stands right over "You:".</summary>
    private bool _hasRoom;

    /// <inheritdoc />
    public override Encoding Encoding => screen.Encoding;

    /// <summary>The same place for a line, with each text drawn as ours once it is shown.</summary>
    /// <param name="give">The framework's place, which takes a line and gives back what replaces it.</param>
    public ShowLine Draw(Func<string, Func<string, bool>?> give) => text =>
    {
        if (findWidth() < NarrowestWindow)
            return give(text.Words) is { } plain ? next => plain(next.Words) : null;

        var slip = Keep(text);
        if (give(slip) is not { } replace)
        {
            _waiting.TryRemove(slip, out _);
            // A chat that has closed takes nothing more, and what a sensor noticed before that is never lost.
            if (text.NoticedAt is not null) WriteBeside(text);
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
    };

    /// <inheritdoc />
    public override void Write(char value) => Write(value.ToString());

    /// <inheritdoc />
    public override void Write(char[] buffer, int index, int count) => Write(new string(buffer, index, count));

    /// <inheritdoc />
    public override void Write(string? value)
    {
        if (string.IsNullOrEmpty(value)) return;

        lock (_gate)
        {
            var (text, done) = ($"{_held}{value}", 0);
            foreach (Match row in SlipRow().Matches(text))
            {
                if (!_waiting.TryRemove(row.Groups["slip"].Value, out var ours)) continue;
                WriteOther(text[done..row.Index]);
                DrawRows(ours);
                done = row.Index + row.Length;
            }

            text = text[done..];
            // Only the beginning of the framework's mark is held back, and it always writes on at once.
            _held = Beginnings.FirstOrDefault(start => text.EndsWith(start, StringComparison.Ordinal)) ?? "";
            WriteOther(text[..^_held.Length]);
        }
    }

    /// <summary>Draws a text of ours, in the place of the empty row that stood over "You:".</summary>
    private void DrawRows(ChatText text)
    {
        // The framework has just gone back to where "You:" began, so the empty row is the one above.
        if (_hasRoom && findWidth() is not null) screen.Write(BackOverRoom);
        screen.Write(_rows.Draw(text, findWidth()));
        (_isUnderRows, _hasRoom) = (true, false);
    }

    /// <summary>Writes what isn't ours, with an empty row between our rows and "You:".</summary>
    private void WriteOther(string text)
    {
        text = text.Replace($"{Accent}{You}", $"{ChatColours.Time}{You}", StringComparison.Ordinal);
        var words = FindWords(text);
        if (_isUnderRows && text.AsSpan(words).StartsWith(You, StringComparison.Ordinal))
        {
            screen.Write(Environment.NewLine);
            _hasRoom = true;
        }
        else if (text.Contains('\n'))
        {
            // The person's row has ended, or goes over several, so the empty one can't be found again.
            _hasRoom = false;
        }

        if (words < text.Length) _isUnderRows = false;
        screen.Write(text);
    }

    /// <summary>Where the first letter stands that is no code for the terminal; the end when there is none.</summary>
    private static int FindWords(string text)
    {
        var at = 0;
        while (at < text.Length && text[at] is '\r' or '\e')
        {
            // A code such as "\e[36m" ends with its first letter.
            if (text[at] is '\e')
                while (at < text.Length && !char.IsAsciiLetter(text[at])) at++;
            at++;
        }

        return Math.Min(at, text.Length);
    }

    /// <inheritdoc />
    public override void Flush() => screen.Flush();

    /// <summary>Writes this as it is, for the codes that set the window itself.</summary>
    public void WriteCode(string code)
    {
        lock (_gate)
        {
            if (hasColour) screen.Write(code);
            screen.Flush();
        }
    }

    /// <summary>Draws this text at once, with no chat between.</summary>
    private void WriteBeside(ChatText text)
    {
        lock (_gate)
        {
            screen.Write(_rows.Draw(text, findWidth()));
            screen.Flush();
        }
    }

    /// <summary>What a slip's row can begin with, the longest first.</summary>
    private static string[] Beginnings { get; } =
        [$"{Accent}{Mark}{EndOfColour}", $"{Accent}{Mark}", Accent];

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
