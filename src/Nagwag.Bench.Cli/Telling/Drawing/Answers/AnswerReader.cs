namespace Nagwag.Bench.Cli.Telling.Drawing.Answers;

/// <summary>
/// Reads what the framework writes of an answer for its own screen, codes and all, and has the words set in our rows.
/// What it tells of a tool is left out, since that is for the log and not for the person.
/// </summary>
/// <param name="screen">Where a question of the chat goes as it is.</param>
/// <param name="rows">The rows of the answer.</param>
/// <param name="onWhole">Is told once the sign and the bar under it both stand.</param>
internal sealed class AnswerReader(TextWriter screen, AnswerRows rows, Action onWhole)
{
    /// <summary>How the framework begins what it tells of a tool.</summary>
    private const string ToolIndent = "  ";

    /// <summary>How it goes on with that in the next row, which doesn't end it.</summary>
    private const string FurtherRow = "\n      ";

    /// <summary>How it begins and ends the line about what a turn cost.</summary>
    private const string CostStart = "turn: ", CostEnd = "\n\n";

    /// <summary>Whether what comes is the rest of a line about a tool.</summary>
    private bool _isOfTool;

    /// <summary>Takes in this piece.</summary>
    public void Write(string text)
    {
        // Alone it isn't the end of a row but the way back to its beginning.
        if (text is not "\r") text = text.ReplaceLineEndings("\n");
        for (var at = 0; at < text.Length;)
        {
            if (rows.IsAsking)
            {
                screen.Write(text is "\r" ? text : text[at..].ReplaceLineEndings());
                return;
            }

            var isCode = text[at] is '\e';
            var end = isCode ? ScreenCodes.FindEnd(text, at) : text.IndexOf('\e', at);
            if (end < 0) end = text.Length;
            if (!isCode) Take(text[at..end]);
            else if (text[end - 1] is 'm') rows.Ink = ScreenCodes.FindInk(text[at..end]);
            else if (rows.Sign.IsAtBar && ScreenCodes.CountRowsUp(text[at..end]) > 0) LeaveBar();
            at = end;
        }
    }

    /// <summary>The bar stands, so a warning that fell due while it was written may come now.</summary>
    private void LeaveBar()
    {
        rows.Sign.ReturnFromBar();
        onWhole();
    }

    private void Take(string piece)
    {
        if (rows.Sign.Stands)
        {
            // The framework takes its turning sign away with this, or goes up from the bar, and else writes beside it.
            if (piece is not "\r") rows.Sign.WriteBeside(piece, rows.Room - 1);
            else if (!rows.Sign.IsAtBar) rows.Sign.Erase();
            return;
        }

        if (piece is "\r" || (rows.Ink is ChatColours.Helper && TakeAccent(piece))) return;

        // Its question comes in a box in the colour of a warning.
        if (rows.Ink is ChatColours.Unsure && piece[0] is '╭')
        {
            rows.IsAsking = true;
            screen.Write($"\e[33m{piece.ReplaceLineEndings()}");
            return;
        }

        // What a turn cost isn't part of what is said.
        if (rows.Ink is ChatColours.Quiet && piece.StartsWith(CostStart, StringComparison.Ordinal) &&
            piece.EndsWith(CostEnd, StringComparison.Ordinal)) return;

        foreach (var letter in LeaveOutTool(piece)) rows.Put(letter);
    }

    /// <summary>What is left of this piece without a line about a tool, which may come in several.</summary>
    private string LeaveOutTool(string piece)
    {
        _isOfTool |= rows is { Ink: not ChatColours.Said, IsAtRowStart: true } &&
                     piece.StartsWith(ToolIndent, StringComparison.Ordinal);
        if (!_isOfTool) return piece;

        var end = piece.Replace(FurtherRow, new string(' ', FurtherRow.Length), StringComparison.Ordinal).IndexOf('\n');
        if (end < 0) return "";

        _isOfTool = false;
        return LeaveOutTool(piece[(end + 1)..]);
    }

    /// <summary>Takes the turning sign, or one of the names the framework puts over thinking and answer.</summary>
    private bool TakeAccent(string piece)
    {
        // Their colours tell the two apart already.
        if (piece is "Thinking\n" or "Answer\n") return true;
        if (piece is not [>= '\u2800' and <= '\u28FF']) return false;

        rows.WriteSign(piece);
        return true;
    }
}
