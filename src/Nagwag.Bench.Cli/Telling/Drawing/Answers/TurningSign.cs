namespace Nagwag.Bench.Cli.Telling.Drawing.Answers;

/// <summary>
/// The framework's sign that turns while the chat waits for the AI. It stands where the next word will come.
/// </summary>
/// <param name="screen">Where it is written.</param>
/// <param name="colours">The chat's colours.</param>
internal sealed class TurningSign(TextWriter screen, ChatColours colours)
{
    private const string EraseRow = "\r\e[0J";
    private const string EraseRowAbove = "\e[1A\r\e[0J";

    /// <summary>Whether an empty row stands over it, which was written for the next word.</summary>
    private bool _hasGap;

    /// <summary>Whether it stands in the last row.</summary>
    public bool Stands { get; private set; }

    /// <summary>Writes it, after what a row begins with.</summary>
    public void Write(string sign, string rowStart, bool hasGap)
    {
        (Stands, _hasGap) = (true, hasGap || _hasGap);
        screen.Write($"{rowStart}{colours.Put(sign, ChatColours.Helper)}");
    }

    /// <summary>Writes this beside it, cut to so many cells.</summary>
    public void WriteBeside(string words, int room) =>
        screen.Write(colours.Put(words.Length > room ? words[..Math.Max(room, 0)] : words, ChatColours.Quiet));

    /// <summary>Takes it away.</summary>
    public void Erase()
    {
        if (Stands) screen.Write(EraseRow);
        Stands = false;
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
