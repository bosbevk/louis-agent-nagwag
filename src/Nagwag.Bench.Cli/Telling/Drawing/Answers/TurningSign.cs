namespace Nagwag.Bench.Cli.Telling.Drawing.Answers;

/// <summary>
/// The framework's sign that turns while the chat waits for the AI. It stands where the next word will come, and the
/// framework's bar may stand under it.
/// </summary>
/// <param name="screen">Where it is written.</param>
/// <param name="colours">The chat's colours.</param>
internal sealed class TurningSign(TextWriter screen, ChatColours colours)
{
    private const string EraseRow = "\r\e[0J";
    private const string EraseRowAbove = "\e[1A\r\e[0J";

    /// <summary>Whether an empty row stands over it, which was written for the next word.</summary>
    private bool _hasGap;

    /// <summary>Its whole row, to write again once the bar stands under it.</summary>
    private string _row = "";

    /// <summary>Whether the bar stands under it already.</summary>
    private bool _hasBar;

    /// <summary>Whether it stands in the last row, or in the one over the bar.</summary>
    public bool Stands { get; private set; }

    /// <summary>Whether the cursor is still in the bar's row. Nothing else may be written then.</summary>
    public bool IsAtBar { get; private set; }

    /// <summary>Writes it, after what a row begins with.</summary>
    public void Write(string sign, string rowStart, bool hasGap)
    {
        (Stands, _hasBar, _hasGap) = (true, false, hasGap || _hasGap);
        _row = $"{rowStart}{colours.Put(sign, ChatColours.Helper)}";
        screen.Write(_row);
    }

    /// <summary>Writes this beside it, cut to so many cells, or in the row under it after a line break.</summary>
    public void WriteBeside(string words, int room)
    {
        // The framework writes its row a second time to put the cursor back, and it stands there already.
        if (_hasBar) return;

        if (words is "\n")
        {
            IsAtBar = true;
            screen.Write(Environment.NewLine);
            return;
        }

        // The framework has seen to it that the bar fits.
        var most = IsAtBar ? words.Length : Math.Clamp(room, 0, words.Length);
        var written = colours.Put(words[..most], ChatColours.Quiet);
        if (!IsAtBar) _row += written;
        screen.Write(written);
    }

    /// <summary>Goes back from the bar to its own row, which is our row and not the framework's.</summary>
    public void ReturnFromBar()
    {
        screen.Write($"\r\e[1A{_row}");
        (IsAtBar, _hasBar) = (false, true);
    }

    /// <summary>Takes it away, and the bar with it.</summary>
    public void Erase()
    {
        if (Stands) screen.Write(IsAtBar ? EraseRowAbove : EraseRow);
        (Stands, IsAtBar, _hasBar) = (false, false, false);
    }

    /// <summary>Takes it away with its empty row, and says whether there was one.</summary>
    public bool EraseWithGap()
    {
        Erase();
        var hadGap = _hasGap;
        if (hadGap) screen.Write(EraseRowAbove);
        _hasGap = false;
        return hadGap;
    }

    /// <summary>A word stands under that empty row now, so it stays.</summary>
    public void KeepGap() => _hasGap = false;
}
