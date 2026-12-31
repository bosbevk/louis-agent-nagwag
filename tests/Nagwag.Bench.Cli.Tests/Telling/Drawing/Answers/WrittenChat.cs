using System.Globalization;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Bench.Cli.Telling.Drawing;

namespace Nagwag.Bench.Cli.Tests.Telling.Drawing.Answers;

/// <summary>
/// A chat that writes to our painter piece by piece as the framework's own screen does, and a window that shows what
/// a person then reads.
/// </summary>
internal sealed class WrittenChat : IDisposable
{
    private const string Accent = "\e[36m";
    private const string Plain = "\e[0m";
    private const string Grey = "\e[90m";

    private readonly StringWriter _screen = new();
    private readonly List<Action> _later = [];
    private bool _isAsking;
    private string _colour = Plain;

    /// <summary>One in a window of this many cells and rows.</summary>
    public WrittenChat(int width = 60, int height = 40)
    {
        Painter = new ChatPainter(_screen, hasColour: true, () => width, Clock)
        {
            Later = _later.Add,
            FindHeight = () => height
        };
        Show = Painter.Draw(Give);
    }

    public FakeTimeProvider Clock { get; } = new();

    public ChatPainter Painter { get; }

    /// <summary>Where the program puts a line of its own.</summary>
    public ShowLine Show { get; }

    /// <summary>What stands in the row under what the person types or waits for; none as it starts.</summary>
    public string Bar { get; init; } = "";

    /// <summary>All that was written, codes too.</summary>
    public string Raw => _screen.ToString();

    /// <summary>The rows as they stand in the window, without colour.</summary>
    public string Rows
    {
        get
        {
            List<string> rows = [""];
            var (row, column) = (0, 0);
            // Not ReplaceLineEndings, which would take a "\r" alone for the end of a row.
            var text = Raw.Replace("\r\n", "\n", StringComparison.Ordinal);
            for (var at = 0; at < text.Length; at++)
            {
                switch (text[at])
                {
                    case '\n':
                        (row, column) = (row + 1, 0);
                        if (row == rows.Count) rows.Add("");
                        break;
                    case '\r':
                        column = 0;
                        break;
                    case '\e':
                        var end = at + 2;
                        while (!char.IsAsciiLetter(text[end])) end++;
                        Obey(text[end], text[(at + 2)..end]);
                        at = end;
                        break;
                    default:
                        rows[row] = $"{rows[row][..column++]}{text[at]}";
                        break;
                }
            }

            return string.Join('\n', rows);

            void Obey(char code, string number)
            {
                if (code is 'A') row -= int.Parse(number, CultureInfo.InvariantCulture);
                if (code is 'C') column += int.Parse(number, CultureInfo.InvariantCulture);
                if (code is not 'J') return;

                rows.RemoveRange(row + 1, rows.Count - row - 1);
                rows[row] = rows[row][..column];
            }
        }
    }

    /// <summary>Asks for a line, and once that is written what waited for it is done.</summary>
    public void Ask()
    {
        Write(Plain, Accent, "You: ", Plain);
        if (Bar.Length > 0) WriteLast("You: ");
        _isAsking = true;
        foreach (var act in _later.ToList()) act();
        _later.Clear();
    }

    /// <summary>The person types this, and the AI begins to answer.</summary>
    public void Type(string line)
    {
        // With each key the whole row is written again, and Enter takes the bar away.
        if (Bar.Length > 0)
        {
            WriteLast("You: ", line);
            Write("\r", "\e[0J", Accent, "You: ", Plain);
        }

        Write($"{line}{Environment.NewLine}");
        _isAsking = false;
        Painter.BeginAnswer();
        Write(Accent, "\nAssistant\n");
    }

    /// <summary>Pieces of the answer as they come from the model.</summary>
    public void Answer(params string[] pieces) => Write([Plain, .. pieces]);

    /// <summary>A line about a tool, in its colour and the rest of it in grey.</summary>
    public void TellTool(string start, string rest, string colour = Grey) =>
        Write(colour, start, Plain, Grey, rest, Environment.NewLine, Plain);

    /// <summary>The turning sign while the chat waits for the model, taken away again.</summary>
    public void Wait(bool isOver = true)
    {
        WriteLast("⠋", " Thinking");
        if (isOver) Write("\r", "\e[0J");
    }

    /// <summary>The answer ends, and the framework writes what it cost.</summary>
    public void End(string cost)
    {
        Write($"\n{Environment.NewLine}", Grey, $"{cost}{Environment.NewLine}{Environment.NewLine}");
        Ask();
    }

    /// <summary>Writes these one by one, but a colour that is on already isn't written again.</summary>
    public void Write(params string[] pieces)
    {
        foreach (var piece in pieces)
        {
            if (piece == _colour) continue;

            if (piece is Accent or Plain or Grey) _colour = piece;
            Painter.Write(piece);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Painter.Dispose();
        _screen.Dispose();
    }

    private Func<string, bool>? Give(string slip)
    {
        if (_isAsking) Write("\r", "\e[0J");
        Write(Accent, "* ", Plain, $"{slip}{Environment.NewLine}");
        if (_isAsking) WriteLast("You: ");
        return _ => false;
    }

    /// <summary>
    /// The last row in the place of the one before it, with the bar under it. The row is then written once more, which
    /// is how the framework puts the cursor back in it.
    /// </summary>
    private void WriteLast(string start, string rest = "")
    {
        if (Bar.Length > 0) Write("\r", "\e[0J");
        Write(Accent, start, Plain, rest);
        if (Bar.Length > 0)
            Write(Environment.NewLine, Grey, Bar, Plain, "\r", "\e[1A", Accent, start, Plain, rest);
    }
}
