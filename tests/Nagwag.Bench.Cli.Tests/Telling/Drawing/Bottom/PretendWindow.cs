using System.Globalization;
using System.Text;

namespace Nagwag.Bench.Cli.Tests.Telling.Drawing.Bottom;

/// <summary>
/// A terminal's window that obeys the codes the chat uses. It keeps each row that scrolls out of its top, as Windows
/// Terminal does, and a test can change its size.
/// </summary>
internal sealed class PretendWindow(int width, int height) : TextWriter
{
    private readonly StringBuilder _raw = new();
    private readonly List<string> _rows = [""];
    private int _top;
    private int _row;
    private int _column;
    private (int Row, int Column) _kept;

    /// <summary>How big it is now.</summary>
    public (int Width, int Height) Size { get; private set; } = (width, height);

    /// <summary>All that was written, codes too.</summary>
    public string Raw => _raw.ToString();

    /// <summary>Every row, those above the window too, without colour.</summary>
    public string All => string.Join('\n', _rows);

    /// <summary>The rows from the first one to the cursor's.</summary>
    public string ToCursor => string.Join('\n', _rows.Take(_row + 1));

    /// <summary>What stands on the window's last row; empty when nothing does.</summary>
    public string LastRow => _rows.ElementAtOrDefault(_top + Size.Height - 1) ?? "";

    /// <inheritdoc />
    public override Encoding Encoding => Encoding.UTF8;

    /// <summary>
    /// A person makes it taller or lower. Rows leave it at the top when they no longer fit, but never the cursor's.
    /// </summary>
    public void Resize(int width, int height)
    {
        Size = (width, height);
        _top = Math.Min(Math.Max(_top, _rows.Count - height), _row);
    }

    /// <inheritdoc />
    public override void Write(char value) => Write(value.ToString());

    /// <inheritdoc />
    public override void Write(string? value)
    {
        _raw.Append(value);
        var text = value ?? "";
        for (var at = 0; at < text.Length; at++)
        {
            switch (text[at])
            {
                case '\n':
                    // Where a file's line ends with one sign, the terminal goes back to the left edge by itself.
                    _column = 0;
                    GoDown();
                    break;
                case '\r':
                    _column = 0;
                    break;
                case '\e' when text[at + 1] is '[':
                    var end = at + 2;
                    while (!char.IsAsciiLetter(text[end])) end++;
                    Obey(text[end], text[(at + 2)..end]);
                    at = end;
                    break;
                case '\e':
                    Obey(text[++at]);
                    break;
                default:
                    Put(text[at]);
                    break;
            }
        }
    }

    /// <summary>Puts a letter at the cursor, on the next row when this one is full.</summary>
    private void Put(char letter)
    {
        if (_column == Size.Width) (_column, _) = (0, GoDown());
        var row = _rows[_row].PadRight(_column);
        _rows[_row] = $"{row[.._column]}{letter}{(row.Length > _column + 1 ? row[(_column + 1)..] : "")}";
        _column++;
    }

    /// <summary>A row down, which scrolls the window from its last one.</summary>
    private int GoDown()
    {
        if (_row == _top + Size.Height - 1) _top++;
        _row++;
        while (_rows.Count <= _row) _rows.Add("");
        return _row;
    }

    /// <summary>A code of one letter: keep the cursor, put it back, or go down.</summary>
    private void Obey(char code)
    {
        if (code is '7') _kept = (_row, _column);
        if (code is '8') (_row, _column) = _kept;
        if (code is 'D') GoDown();
    }

    /// <summary>A code with a number: where the cursor goes, or what is cleared.</summary>
    private void Obey(char code, string number)
    {
        var count = int.TryParse(number.Split(';')[0], CultureInfo.InvariantCulture, out var given) ? given : 1;
        var last = _top + Size.Height - 1;
        switch (code)
        {
            case 'A':
                _row = Math.Max(_row - count, _top);
                break;
            case 'B':
                _row = Math.Min(_row + count, last);
                break;
            case 'C':
                _column += count;
                break;
            case 'H':
                (_row, _column) = (Math.Min(_top + count - 1, last), 0);
                break;
            case 'K':
                _rows[_row] = "";
                break;
            case 'J':
                _rows.RemoveRange(_row + 1, _rows.Count - _row - 1);
                if (_rows[_row].Length > _column) _rows[_row] = _rows[_row][.._column];
                break;
        }

        while (_rows.Count <= _row) _rows.Add("");
    }
}
