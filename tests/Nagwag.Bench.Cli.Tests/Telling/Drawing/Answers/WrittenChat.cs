using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Bench.Cli.Telling.Drawing;
using Nagwag.Bench.Cli.Telling.Drawing.Bottom;
using Nagwag.Bench.Cli.Tests.Telling.Drawing.Bottom;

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

    private readonly LastRow _lastRow;
    private readonly List<Action> _later = [];
    private bool _isAsking;
    private string _colour = Plain;

    /// <summary>One in a window of this many cells and rows.</summary>
    public WrittenChat(int width = 60, int height = 40)
    {
        Window = new PretendWindow(width, height);
        _lastRow = new LastRow(Window, () => Window.Size);
        Painter = new ChatPainter(_lastRow, hasColour: true, () => width, Clock)
        {
            Later = _later.Add,
            FindHeight = () => height - _lastRow.Taken
        };
        Show = Painter.Draw(Give);
    }

    public FakeTimeProvider Clock { get; } = new();

    public ChatPainter Painter { get; }

    /// <summary>Where the program puts a line of its own.</summary>
    public ShowLine Show { get; }

    /// <summary>The window it writes to.</summary>
    public PretendWindow Window { get; }

    /// <summary>What stands on the window's last row; none as it starts.</summary>
    public string Bar
    {
        init => _lastRow.TrySet(value);
    }

    /// <summary>All that was written, codes too.</summary>
    public string Raw => Window.Raw;

    /// <summary>The rows of the chat, without colour, those that left the window at its top too.</summary>
    public string Rows => Window.ToCursor;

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
        Window.Dispose();
    }

    private Func<string, bool>? Give(string slip)
    {
        if (_isAsking) Write("\r", "\e[0J");
        Write(Accent, "* ", Plain, $"{slip}{Environment.NewLine}");
        if (_isAsking) WriteLast("You: ");
        return _ => false;
    }

    /// <summary>The chat's last row, in the place where the cursor stands.</summary>
    private void WriteLast(string start, string rest = "") => Write(Accent, start, Plain, rest);
}
