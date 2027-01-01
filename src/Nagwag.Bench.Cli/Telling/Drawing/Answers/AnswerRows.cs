using System.Text;

namespace Nagwag.Bench.Cli.Telling.Drawing.Answers;

/// <summary>
/// Sets what the AI answers in rows under "Orbi:", word by word as it comes. An event may stand between two of its
/// sentences, and one that was half written is then taken back and written again after it.
/// </summary>
/// <param name="screen">Where it writes.</param>
/// <param name="colours">The chat's colours.</param>
/// <param name="findSize">How many cells and rows the window has now; none when nobody can say.</param>
/// <param name="onPause">Is told each time an event could come.</param>
internal sealed class AnswerRows(TextWriter screen, ChatColours colours, Func<(int? Width, int? Height)> findSize,
    Action onPause)
{
    /// <summary>What stands before the first word of an answer. Its other rows begin under that word.</summary>
    public const string Label = "Orbi: ";

    /// <summary>The fewest cells a row's words get, however narrow the window.</summary>
    private const int FewestCells = 8;

    private readonly StringBuilder _word = new();
    private readonly OpenSentence _sentence = new();

    /// <summary>The words that were taken back and still have to be written again.</summary>
    private IReadOnlyList<OpenSentence.Word> _again = [];

    private int _spaces;
    private int _column;
    private int _row;

    /// <summary>Where a row that the window broke goes on.</summary>
    private int _further = Label.Length;

    private bool _needsLabel;
    private bool _isBroken;

    /// <summary>Whether an empty row is due before the next word, and whether anything stands above it.</summary>
    private (bool IsDue, bool HasAbove) _gap;

    /// <summary>Whether an answer is being written.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Whether one of the chat's own questions is open. Only the framework may touch its rows.</summary>
    public bool IsAsking { get; set; }

    /// <summary>The framework's sign that it waits for the AI.</summary>
    public TurningSign Sign { get; } = new(screen, colours);

    /// <summary>How many cells a row has for words.</summary>
    public int Room => FindRoom() - Label.Length;

    /// <summary>
    /// Whether an event could come now: no sentence is half written, or the one that is can be taken back.
    /// </summary>
    public bool CanPause => _sentence.Start is null || CanTakeBack;

    private bool CanTakeBack => _sentence.CanBeTakenBack(_row, findSize());

    /// <summary>Whether nothing stands in the last row, and no word is on its way there.</summary>
    public bool IsAtRowStart => _column == 0 && _word.Length == 0 && _again.Count == 0;

    /// <summary>Whether words of the answer stand under the last label.</summary>
    public bool HasSpoken => IsOpen && !(_needsLabel && IsAtRowStart);

    /// <summary>The colour of what comes from now on.</summary>
    public string Ink
    {
        get;
        set
        {
            FlushWord();
            field = value;
        }
    } = ChatColours.Said;

    /// <summary>An answer begins, straight under the person's line or with an empty row before it.</summary>
    public void Open(bool hasGap)
    {
        (IsOpen, IsAsking, _needsLabel, _isBroken) = (true, false, true, false);
        (_gap, _column, _spaces) = ((hasGap, hasGap), 0, 0);
        Sign.KeepGap();
        _word.Clear();
        _sentence.Take();
        _again = [];
        // The framework writes a colour only when it changes, and the one of "Assistant" is still on.
        Ink = ChatColours.Helper;
    }

    /// <summary>The answer is over: its last word is written and its last row ended.</summary>
    public void Close()
    {
        FlushWord();
        _sentence.Take();
        EndRow();
        IsOpen = false;
    }

    /// <summary>The question has its answer. What comes after it has the label again.</summary>
    public void EndQuestion()
    {
        _sentence.Take();
        (IsAsking, _needsLabel, _gap) = (false, true, (false, true));
    }

    /// <summary>
    /// Makes room for an event after the last whole sentence, and has the answer go on under a label of its own. It
    /// tells whether words of the answer stand right above the event.
    /// </summary>
    public bool Interrupt()
    {
        if (!IsOpen) return false;

        if (Sign.EraseWithGap()) _row--;
        var hasSpoken = !_needsLabel;
        if (CanTakeBack && _sentence.Start is { } start && !_sentence.EndsBefore(_word.ToString()))
        {
            hasSpoken = !start.NeedsLabel;
            TakeBack(start);
        }
        else
        {
            _sentence.Take();
            if (_column > 0) (_spaces, _isBroken) = (0, true);
        }

        EndRow();
        (_needsLabel, _gap) = (true, (true, true));
        return hasSpoken;
    }

    /// <summary>Writes again what was taken back for an event.</summary>
    public void Resume()
    {
        var (words, spaces) = (_again, _spaces);
        _again = [];
        if (words.Count == 0) return;

        foreach (var word in words)
        {
            _spaces = word.Spaces;
            WriteWord(word.Text, word.Ink);
        }

        _spaces = spaces;
    }

    /// <summary>Takes the next letter. A word is written once it is whole.</summary>
    public void Put(char letter)
    {
        if (letter is not ('\n' or ' ' or '\t'))
        {
            _word.Append(letter);
            return;
        }

        // The space after a mark that a line begins with belongs to it.
        var isLineStart = _column == 0 && !_isBroken && _again.Count == 0;
        if (isLineStart && MarkdownMarks.TakeOffLine(_word) && letter is not '\n') return;

        FlushWord();
        if (letter is not '\n')
        {
            _spaces++;
            return;
        }

        (_spaces, _isBroken) = (0, false);
        _sentence.Take();
        if (_column == 0) _gap.IsDue = true;
        EndRow();
        onPause();
    }

    /// <summary>Shows the turning sign where the next word will come.</summary>
    public void WriteSign(string sign)
    {
        FlushWord();
        var hasGap = WriteGap();
        // The label stays due, since the sign is taken away again.
        Sign.Write(sign, RowStart, hasGap);
    }

    private void TakeBack(OpenSentence.Place start)
    {
        screen.Write(start.BackFrom(_row));
        (_row, _column, _isBroken) = (start.Row, start.Column, start.Column > 0 || start.IsBroken);
        _again = _sentence.Take();
    }

    private void FlushWord()
    {
        Resume();
        // A word is whole here, however many pieces it came in.
        var word = MarkdownMarks.TakeOut(_word.ToString());
        _word.Clear();
        if (word.Length > 0) WriteWord(word, Ink);
    }

    /// <summary>Writes this word, in the next row when this one has no room for it.</summary>
    private void WriteWord(string word, string ink)
    {
        if (_sentence.EndsBefore(word))
        {
            _sentence.Take();
            onPause();
        }

        _sentence.Begin(FindPlace());
        var written = new OpenSentence.Word(word, _spaces, ink);
        var room = FindRoom();
        if (_column > 0 && _column + _spaces + ChatRows.CountCells(word) > room) BreakRow();
        // It begins here when an event has just cut the one before.
        _sentence.Begin(FindPlace());
        if (_column == 0) StartRow(room);
        else WriteSpaces();

        var row = new StringBuilder();
        foreach (var letter in ChatRows.Letters(word))
        {
            var cells = ChatRows.CountCells(letter);
            // Only a word longer than a whole row is cut.
            if (_column + cells > room)
            {
                screen.Write(colours.Put(row.ToString(), ink));
                row.Clear();
                BreakRow();
                StartRow(room);
            }

            row.Append(letter);
            _column += cells;
        }

        screen.Write(colours.Put(row.ToString(), ink));
        // A word that an event has cut in two stays as it is.
        if (_sentence.Start is not null) _sentence.Add(written);
    }

    private string RowStart => _needsLabel ? colours.Put(Label, ChatColours.Helper) : new string(' ', Label.Length);

    private OpenSentence.Place FindPlace() => new(_row, _column, findSize().Width, _needsLabel, _isBroken);

    private void StartRow(int room)
    {
        WriteGap();
        screen.Write(RowStart);
        Sign.KeepGap();
        (_needsLabel, _gap.HasAbove, _column) = (false, true, Label.Length);
        // Words that begin further in go on there too, as in a list.
        if (!_isBroken) _further = Math.Min(Label.Length + _spaces, room / 2);
        else _spaces = Math.Max(_further - Label.Length, 0);
        WriteSpaces();
    }

    private void WriteSpaces()
    {
        screen.Write(new string(' ', _spaces));
        (_column, _spaces) = (_column + _spaces, 0);
    }

    private bool WriteGap()
    {
        var isWritten = _gap is { IsDue: true, HasAbove: true };
        if (isWritten) WriteRowEnd();
        _gap.IsDue = false;
        return isWritten;
    }

    private void BreakRow()
    {
        (_spaces, _isBroken) = (0, true);
        EndRow();
        // A sentence that can't be taken back is left at the end of a row, when an event has to come.
        if (!CanTakeBack) onPause();
    }

    private void EndRow()
    {
        if (_column > 0) WriteRowEnd();
        _column = 0;
    }

    private void WriteRowEnd()
    {
        screen.Write(Environment.NewLine);
        _row++;
    }

    /// <summary>The last cell stays free, since some terminals begin a row of their own once it is filled.</summary>
    private int FindRoom() => Math.Max(findSize().Width - 1 ?? int.MaxValue, Label.Length + FewestCells);
}
