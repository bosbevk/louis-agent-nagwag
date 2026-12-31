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
        _isAsking = true;
        foreach (var act in _later.ToList()) act();
        _later.Clear();
    }

    /// <summary>The person types this, and the AI begins to answer.</summary>
    public void Type(string line)
    {
        Write($"{line}{Environment.NewLine}");
        _isAsking = false;
        Painter.BeginAnswer();
        Write(Accent, "\nAssistant\n", Plain);
    }

    /// <summary>Pieces of the answer as they come from the model.</summary>
    public void Answer(params string[] pieces) => Write(pieces);

    /// <summary>A line about a tool, in its colour and the rest of it in grey.</summary>
    public void TellTool(string start, string rest, string colour = Grey) =>
        Write(colour, start, Plain, Grey, rest, Environment.NewLine, Plain);

    /// <summary>The turning sign while the chat waits for the model, taken away again.</summary>
    public void Wait(bool isOver = true)
    {
        Write(Accent, "⠋", Plain, " Thinking");
        if (isOver) Write("\r", "\e[0J");
    }

    /// <summary>The answer ends, and the framework writes what it cost.</summary>
    public void End(string cost)
    {
        Write($"\n{Environment.NewLine}", Grey, $"{cost}{Environment.NewLine}{Environment.NewLine}");
        Ask();
    }

    /// <summary>Writes these as they are, one by one.</summary>
    public void Write(params string[] pieces)
    {
        foreach (var piece in pieces) Painter.Write(piece);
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
        if (_isAsking) Write(Accent, "You: ", Plain);
        return _ => false;
    }
}
