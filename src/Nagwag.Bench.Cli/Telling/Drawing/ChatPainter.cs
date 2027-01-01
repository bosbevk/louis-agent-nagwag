using System.Text;
using Nagwag.Bench.Cli.Telling.Drawing.Answers;
using Nagwag.Bench.Cli.Telling.Drawing.Answers.Waiting;
using Nagwag.Bench.Cli.Telling.Drawing.Room;
using Nagwag.Bench.Cli.Telling.Drawing.Slips;
using Nagwag.Bench.Cli.Typing.Answering;

namespace Nagwag.Bench.Cli.Telling.Drawing;

/// <summary>
/// The way to the screen that draws the chat's own lines as the approved picture has them, and the AI's answers under
/// "Orbi:". All else that is written goes through as it is, but for the colour of "You:".
/// </summary>
/// <remarks>
/// Decorator (Gang of Four). The framework gives such a line a star, one indent and none of our colours, and it alone
/// knows when there is room for one beside what a person types. So it is given a slip in place of the text, and where
/// the slip reaches the screen the text is drawn.
/// </remarks>
/// <param name="screen">Where it writes.</param>
/// <param name="hasColour">Whether the screen shows colour.</param>
/// <param name="findWidth">How many cells the window has now; none when it goes to a file.</param>
/// <param name="clock">The time, for a warning that waits for the end of an answer.</param>
internal sealed class ChatPainter(TextWriter screen, bool hasColour, Func<int?> findWidth, TimeProvider clock)
    : TextWriter, IAnswerPlace
{
    /// <summary>What the framework asks a person with.</summary>
    private const string You = "You: ";

    /// <summary>The same in the framework's colour, as it stands in a window.</summary>
    private const string RichYou = $"\e[36m{You}";

    /// <summary>What the framework writes before an answer in a window, and where it shows no colour.</summary>
    private const string AnswerStart = "\e[36m\nAssistant\n", PlainAnswerStart = "\nAssistant: ";

    /// <summary>One row up, and everything from there on cleared.</summary>
    private const string BackOverRoom = "\e[1A\r\e[0J";

    /// <summary>Narrower than this the framework could cut a slip in two, and nobody would find it.</summary>
    private const int NarrowestWindow = 16;

    // Never held while the framework is given a line, since the framework writes here under a lock of its own.
    private readonly Lock _gate = new();
    private readonly LineSlips _slips = new();
    private readonly ChatRows _rows = new(new ChatColours(hasColour));
    private readonly RoomOverYou _room = new();

    /// <summary>What was written of the framework's mark, until what follows says whose it is.</summary>
    private string _begun = "";

    /// <summary>Whether rows of ours stand last on the screen.</summary>
    private bool _isUnderRows;

    /// <summary>Whether what a person and the AI said stands last on the screen, and no event.</summary>
    private bool _isAfterTalk;

    /// <summary>Whether the framework draws in colour, and so has room for our lines at any time.</summary>
    private bool _isRich;

    /// <summary>Does something a moment later on another thread, once the framework's own write is over.</summary>
    public Action<Action> Later { get; init; } = act => Task.Run(act);

    /// <summary>How many rows the window has now; none when nobody can say.</summary>
    public Func<int?> FindHeight { get; init; } = () => null;

    /// <inheritdoc />
    public override Encoding Encoding => screen.Encoding;

    private AnswerRows Answer =>
        field ??= new AnswerRows(screen, new ChatColours(hasColour), () => (findWidth(), FindHeight()), ShowDue);

    private AnswerReader Reader => field ??= new AnswerReader(screen, Answer, ShowDue);

    private HeldTexts Held => field ??= new HeldTexts(clock, OnTime);

    /// <summary>The same place for a line, with each text drawn as ours once it is shown.</summary>
    /// <param name="give">The framework's place, which takes a line and gives back what replaces it.</param>
    public ShowLine Draw(Func<string, Func<string, bool>?> give) => text =>
    {
        var held = new HeldText(text, waited => Give(waited, give));
        if (!TryHold(held)) return Give(text, give);

        return next => TryChange(held, next) || held.TryReplace(next);
    };

    /// <inheritdoc />
    public void BeginAnswer()
    {
        // Without colour the framework itself has our lines wait for the end of an answer.
        lock (_gate) (Held.IsAnswering, _isAfterTalk) = (_isRich, _isRich);
    }

    /// <inheritdoc />
    public void LeaveAnswer()
    {
        lock (_gate)
        {
            (Held.IsAnswering, _isAfterTalk) = (false, false);
            GiveBack();
        }
    }

    /// <inheritdoc />
    public void EndQuestion()
    {
        lock (_gate)
        {
            if (!Answer.IsAsking) return;

            Answer.EndQuestion();
            _isAfterTalk = true;
            ShowDue();
        }
    }

    /// <summary>Writes what still waits, as the chat closes.</summary>
    public void WriteWaiting()
    {
        lock (_gate)
        {
            CloseAnswer();
            foreach (var held in Held.TakeAll()) DrawRows(held.Text);
            screen.Flush();
        }
    }

    /// <inheritdoc />
    public override void Write(char value) => Write(value.ToString());

    /// <inheritdoc />
    public override void Write(char[] buffer, int index, int count) => Write(new string(buffer, index, count));

    /// <inheritdoc />
    public override void Write(string? value)
    {
        if (string.IsNullOrEmpty(value)) return;

        lock (_gate)
        {
            var (text, done) = ($"{_begun}{value}", 0);
            foreach (var (row, ours) in _slips.TakeFrom(text))
            {
                WriteOther(text[done..row.Start]);
                DrawRows(ours);
                done = row.End.Value;
            }

            var end = text.Length - LineSlips.CountBegun(text[done..]);
            _begun = text[end..];
            WriteOther(text[done..end]);
        }
    }

    /// <inheritdoc />
    public override void Flush() => screen.Flush();

    /// <summary>Writes this as it is, for the codes that set the window itself.</summary>
    public void WriteCode(string code)
    {
        lock (_gate)
        {
            if (hasColour) screen.Write(code);
            screen.Flush();
        }
    }

    private Func<ChatText, bool>? Give(ChatText text, Func<string, Func<string, bool>?> give)
    {
        if (findWidth() < NarrowestWindow)
            return give(text.Words) is { } plain ? next => plain(next.Words) : null;

        var replace = _slips.Give(text, give);
        // A chat that has closed takes nothing more, and what a sensor noticed before that is never lost.
        if (replace is null && text.NoticedAt is not null) WriteBeside(text);
        return replace;
    }

    /// <summary>Draws this text at once, with no chat between.</summary>
    private void WriteBeside(ChatText text)
    {
        lock (_gate)
        {
            screen.Write(_rows.Draw(text, findWidth()));
            screen.Flush();
        }
    }

    private bool TryHold(HeldText held)
    {
        lock (_gate) return Held.TryAdd(held);
    }

    private bool TryChange(HeldText held, ChatText next)
    {
        lock (_gate) return Held.TryChange(held, next);
    }

    /// <summary>Gives the framework what waited, which has it stand above what the person types.</summary>
    private void GiveBack()
    {
        if (!Held.TryBeginGiving()) return;

        Later(() =>
        {
            while (TakeNext() is { } held) held.Give();
        });
    }

    private HeldText? TakeNext()
    {
        lock (_gate) return Held.TakeNext();
    }

    /// <summary>A warning has waited for the end of the answer long enough.</summary>
    private void OnTime()
    {
        lock (_gate)
        {
            if (Held.IsLate || Answer.CanPause) ShowDue();
            screen.Flush();
        }
    }

    /// <summary>Shows a warning that is due, and has the answer go on after it.</summary>
    private void ShowDue()
    {
        if (!Held.IsAnswering || !Held.IsDue || Answer.IsAsking || Answer.Sign.IsAtBar) return;

        foreach (var held in Held.TakeWarnings()) DrawRows(held.Text);
        Answer.Resume();
    }

    /// <summary>Draws a text of ours, in the place of the empty row that stood over "You:".</summary>
    private void DrawRows(ChatText text)
    {
        _isAfterTalk |= Answer.Interrupt();
        // What an answer cut off from the lines above it says its own time.
        if (_isAfterTalk && text is { Hangs: true, Alone: { } alone })
            text = text with { Words = alone, Hangs = false };
        var rows = _rows.Draw(text, findWidth());
        // The framework has just gone back to where "You:" began, so the empty row is the one above.
        if (_room.GivesWayTo(rows) && findWidth() is not null) screen.Write(BackOverRoom);
        if (_isAfterTalk && !rows.StartsWith(Environment.NewLine, StringComparison.Ordinal))
            screen.Write(Environment.NewLine);
        screen.Write(rows);
        (_isUnderRows, _isAfterTalk) = (true, false);
        _room.Forget();
    }

    /// <summary>Writes what isn't ours: an answer in its rows, and all else with an empty row over "You:".</summary>
    private void WriteOther(string text)
    {
        if (text.EndsWith(RichYou, StringComparison.Ordinal)) EndAnswer();
        if (Answer.IsOpen)
        {
            Reader.Write(text);
            return;
        }

        if (text.EndsWith(AnswerStart, StringComparison.Ordinal))
        {
            // The framework's line breaks go too, so the answer stands right under the question.
            Answer.Open(hasGap: Held.IsAnswering && !_isAfterTalk);
            (Held.IsAnswering, _isAfterTalk, _isUnderRows) = (true, true, false);
            _room.Forget();
            return;
        }

        // In a window the person's Enter has ended their row already. A file has only what is written.
        if (text is PlainAnswerStart) text = $"{(findWidth() is null ? "\n" : "")}{AnswerRows.Label}";
        text = text.Replace(RichYou, $"{ChatColours.Time}{You}", StringComparison.Ordinal)
            .Replace(ScreenCodes.Grey, ChatColours.Quiet, StringComparison.Ordinal);
        var words = ScreenCodes.FindWords(text);
        if (text.AsSpan(words).StartsWith(You, StringComparison.Ordinal))
        {
            if (_isUnderRows) screen.Write(Environment.NewLine);
            _room.Put(isOurs: _isUnderRows, isFree: !_isAfterTalk);
        }

        _room.Follow(text);
        if (words < text.Length) _isUnderRows = false;
        screen.Write(text);
    }

    /// <summary>The framework asks for a line in colour, so no answer runs any more.</summary>
    private void EndAnswer()
    {
        CloseAnswer();
        (_isRich, Held.IsAnswering) = (true, false);
        GiveBack();
    }

    private void CloseAnswer()
    {
        if (!Answer.IsOpen) return;

        _isAfterTalk |= Answer.HasSpoken;
        Answer.Close();
        _isUnderRows = true;
    }
}
