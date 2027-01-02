using System.Text;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Telling.Drawing.Answers;

namespace Nagwag.Bench.Cli.Telling.Drawing.Bottom;

/// <summary>
/// The way to the screen that keeps one line on the window's last row, whatever the chat writes above it. Without such
/// a line everything goes through as it is.
/// </summary>
/// <remarks>
/// Decorator (Gang of Four). The line goes before each write and comes back after it, in one piece. So the window
/// scrolls as it always does, every row of the chat stays in the terminal's memory and no old line among them. A region
/// that scrolls by itself would also do it, but one left behind by a program that was killed spoils the next one.
/// </remarks>
/// <param name="screen">Where it writes.</param>
/// <param name="findSize">How big the window is now; none when nobody can say.</param>
/// <seealso href="https://learn.microsoft.com/windows/console/console-virtual-terminal-sequences">Microsoft: console virtual terminal sequences</seealso>
internal sealed class LastRow(TextWriter screen, Func<(int Width, int Height)?> findSize) : TextWriter
{
    /// <summary>A window with fewer rows than this has none to spare.</summary>
    private const int FewestRows = 3;

    /// <summary>Keeps the cursor's place and colour, and puts them back.</summary>
    private const string Keep = "\e7", PutBack = "\e8";

    /// <summary>To the last row, whichever that is: a terminal stops there by itself.</summary>
    private const string GoThere = "\e[999;1H";

    private const string Erase = $"{Keep}{GoThere}\e[2K{PutBack}";

    /// <summary>One row down and up again, which scrolls the window only when the cursor is on its last row.</summary>
    private const string MakeRoom = "\eD\e[A";

    /// <summary>Clears all rows under the cursor's.</summary>
    private const string EraseUnder = $"{MakeRoom}{Keep}\e[B\r\e[0J{PutBack}";

    /// <summary>A line too long is cut by the terminal, so it never takes a second row.</summary>
    private const string CutLong = "\e[?7l", BreakLong = "\e[?7h";

    private readonly Lock _gate = new();
    private string _line = "";
    private bool _isHidden;

    /// <summary>The window in which the line stands now; none while it stands nowhere.</summary>
    private (int Width, int Height)? _drawnIn;

    /// <summary>How many rows of what a person types stand under the cursor's.</summary>
    private int _typedUnder;

    /// <summary>How many rows of the window aren't the chat's.</summary>
    public int Taken
    {
        get
        {
            lock (_gate) return _drawnIn is null ? 0 : 1;
        }
    }

    /// <inheritdoc />
    public override Encoding Encoding => screen.Encoding;

    /// <summary>Puts this line there, or none for an empty text. It says no where there is no window.</summary>
    public bool TrySet(string line)
    {
        lock (_gate)
        {
            if (findSize() is null) return false;

            _line = VisibleText.Escape(line);
            WriteOver("");
            return true;
        }
    }

    /// <summary>Takes the line away until <see cref="Show"/>, for whoever may write here next.</summary>
    public void Hide() => SetHidden(true);

    /// <summary>Puts the line back.</summary>
    public void Show() => SetHidden(false);

    /// <inheritdoc />
    public override void Write(char value) => Write(value.ToString());

    /// <inheritdoc />
    public override void Write(char[] buffer, int index, int count) => Write(new string(buffer, index, count));

    /// <inheritdoc />
    public override void Write(string? value)
    {
        if (string.IsNullOrEmpty(value)) return;

        lock (_gate) WriteOver(value);
    }

    /// <inheritdoc />
    public override void Flush() => screen.Flush();

    /// <summary>Hides the line or shows it, and draws that at once.</summary>
    private void SetHidden(bool isHidden)
    {
        lock (_gate)
        {
            _isHidden = isHidden;
            WriteOver("");
        }
    }

    /// <summary>Writes this with the line out of its way, and puts the line back. The gate is held.</summary>
    private void WriteOver(string text)
    {
        var size = _isHidden || _line.Length == 0 ? null : findSize();
        var before = FindErase(size);
        Follow(text);
        _drawnIn = size is { } window && HasRoom(window) ? size : null;
        var after = _drawnIn is null
            ? ""
            : $"{MakeRoom}{Keep}{GoThere}\e[2K{CutLong}{ChatColours.Quiet}{_line}{BreakLong}{PutBack}";
        if (before.Length + text.Length + after.Length > 0) screen.Write($"{before}{text}{after}");
    }

    /// <summary>
    /// What takes the line away. In a window of another size it may stand on any row under the chat, or on two. Rows
    /// that are typed there are left, since the next key has all of them cleared and drawn again.
    /// </summary>
    private string FindErase((int Width, int Height)? size) => _drawnIn switch
    {
        null => "",
        { } drawn when size is { } now && now != drawn && _typedUnder == 0 => EraseUnder,
        _ => Erase
    };

    /// <summary>Whether the whole line fits on one row and leaves the chat enough of them.</summary>
    private bool HasRoom((int Width, int Height) window) =>
        window.Height >= FewestRows && ChatRows.CountCells(_line) < window.Width;

    /// <summary>Follows the cursor back up into what a person types, and down again.</summary>
    private void Follow(string text)
    {
        for (var at = 0; at < text.Length;)
        {
            var end = text[at] is '\e' ? ScreenCodes.FindEnd(text, at) : at + 1;
            var code = text[at..end];
            _typedUnder = code switch
            {
                "\n" => Math.Max(_typedUnder - 1, 0),
                "\e[0J" or "\e[J" => 0,
                _ => _typedUnder + ScreenCodes.CountRowsUp(code)
            };
            at = end;
        }
    }
}
