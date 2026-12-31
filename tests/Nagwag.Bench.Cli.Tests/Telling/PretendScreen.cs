using Nagwag.Bench.Cli.Telling;
using Nagwag.Bench.Cli.Telling.Drawing;

namespace Nagwag.Bench.Cli.Tests.Telling;

/// <summary>
/// The open chat's screen as the framework keeps it: a line stands there at once, or waits while a question is open and
/// can then still be replaced, after all else that waits.
/// </summary>
internal sealed class PretendScreen
{
    private readonly Lock _gate = new();
    private readonly List<Line> _lines = [];
    private readonly ManualResetEventSlim _open = new(initialState: true);
    private volatile bool _holds;

    /// <summary>What happens as a line is given, before it is taken; nothing until a test says so.</summary>
    public Action<string> OnShow { get; set; } = _ => { };

    /// <summary>What happens once a line that waits was asked with the same words whether it still does.</summary>
    public Action AfterTheLook { get; set; } = () => { };

    /// <summary>Everything on it, waiting or not, as it stands now.</summary>
    public IReadOnlyList<string> Texts
    {
        get
        {
            lock (_gate) return [.. _lines.Select(line => line.Text.Words)];
        }
    }

    /// <summary>The same, row for row as it is drawn in a window this wide.</summary>
    public string Draw(int? width, bool hasColour = false)
    {
        var rows = new ChatRows(new ChatColours(hasColour));
        lock (_gate) return string.Concat(_lines.Select(line => rows.Draw(line.Text, width))).ReplaceLineEndings("\n");
    }

    /// <summary>Holds back what comes from now on, as an open question does.</summary>
    public void Hold() => _holds = true;

    /// <summary>Shows all that waits, as the answer to the question does.</summary>
    public void LetThrough()
    {
        lock (_gate)
        {
            _holds = false;
            foreach (var line in _lines) line.Waits = false;
        }
    }

    /// <summary>Blocks whoever writes, as a terminal does while a person selects text in it.</summary>
    public void Block() => _open.Reset();

    /// <summary>Lets whoever writes go on.</summary>
    public void Unblock() => _open.Set();

    /// <summary>The chat's place for a line.</summary>
    public ShowLine Show => text =>
    {
        _open.Wait();
        OnShow(text.Words);
        var line = new Line(text, _holds);
        lock (_gate) _lines.Add(line);
        return next => TryReplace(line, next);
    };

    /// <summary>Puts these words in the line's place while it waits.</summary>
    private bool TryReplace(Line line, ChatText next)
    {
        _open.Wait();
        bool isLook;
        lock (_gate)
        {
            if (!line.Waits) return false;
            isLook = line.Text == next;
            line.Text = next;
            _lines.Remove(line);
            _lines.Add(line);
        }

        if (isLook) AfterTheLook();
        return true;
    }

    /// <summary>One line, and whether a person can't see it yet.</summary>
    private sealed class Line(ChatText text, bool waits)
    {
        public ChatText Text { get; set; } = text;
        public bool Waits { get; set; } = waits;
    }
}
