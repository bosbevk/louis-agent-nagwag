using System.Threading.Channels;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.Eye;
using Nagwag.Bench.Cli.Messages.LinesLog;
using Nagwag.Bench.Cli.Telling.Away;
using Nagwag.Bench.Cli.Telling.Blocks;
using Nagwag.Bench.Cli.Telling.Drawing;
using Nagwag.Bench.Cli.Telling.Noticing;
using Nagwag.Bench.Cli.Telling.Turns;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;

namespace Nagwag.Bench.Cli.Telling;

/// <summary>
/// Says in the chat what the door lets through, and answers the words a person types to the program. Whoever has news
/// hands it in from any thread and never waits, whatever the screen does.
/// </summary>
/// <remarks>
/// Producer and consumer. A terminal can block for as long as a person selects text in it, and the listening may never
/// wait for that, so everything goes through one queue. One reader has both the door and the screen: whether a text
/// still waits, and what then joins it, are asked and done with nothing in between.
/// </remarks>
internal sealed class ToldLines : ITypedAnswers, IAsyncDisposable
{
    /// <summary>How often the door is asked whether time alone brings something.</summary>
    private static readonly TimeSpan Beat = TimeSpan.FromSeconds(1);

    /// <summary>The longest a typed word waits for its answer to be shown, and the end for what still runs.</summary>
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(1);

    private readonly Channel<Action> _turns =
        Channel.CreateUnbounded<Action>(new UnboundedChannelOptions { SingleReader = true });

    private readonly LineDoor _door;
    private readonly LineWords _words;
    private readonly WaitingText _last;
    private readonly WaitingText _passing;
    private readonly BlockPlace _place;
    private readonly AwakeNotices _notices;
    private readonly AwayOnce _away;
    private readonly ShowLine _show;
    private readonly NoticingSensors _sensors;
    private readonly TimeProvider _clock;
    private readonly Task _telling;

    /// <summary>The end of the listening or the chat, once told. It answers every word typed later.</summary>
    private News? _lastWord;

    private int _timeWaits;
    private volatile bool _isOfferStanding;
    private volatile ShownOffer? _offer;

    /// <summary>One that tells already.</summary>
    /// <param name="limits">How often the chat may speak first.</param>
    /// <param name="show">Where a line goes.</param>
    /// <param name="sensors">The sensors the Eye has.</param>
    /// <param name="clock">The time, for the door and for the words.</param>
    /// <param name="log">Where a line that was lost is written down, by the kind of fault alone.</param>
    public ToldLines(LineLimits limits, ShowLine show, NoticingSensors sensors, TimeProvider clock, ILogger log)
    {
        _door = new LineDoor(limits, clock);
        _words = new LineWords(clock, log);
        _place = new BlockPlace(_words.Timed(show), clock, turn => _turns.Writer.TryWrite(turn));
        _show = _place.Show;
        _last = new WaitingText(_show);
        _passing = new WaitingText(_show);
        _notices = new AwakeNotices(_show, clock);
        (_sensors, _clock, _away) = (sensors, clock, new AwayOnce(clock));
        _telling = Task.Run(TellAsync);
    }

    /// <summary>
    /// Whether the watch says what is in each photo, so what a sensor noticed waits a moment to stand above it.
    /// </summary>
    public bool AwaitsPhotos { init => _place.AwaitsPhotos = value; }

    /// <summary>
    /// Whether the AI looks after what moves, so each event has one line in the form of a photo's block, and no
    /// count of movements is ever said.
    /// </summary>
    public bool IsAwake { get; init; }

    /// <summary>Hands in news. What comes of it is said when its turn comes.</summary>
    public void Tell(News news) => _turns.Writer.TryWrite(() => Take(news));

    /// <summary>
    /// Shows a short line that only says the watching goes on. It takes the place of an earlier one that can't be seen
    /// yet.
    /// </summary>
    public void SayPassing(ChatText text) => _turns.Writer.TryWrite(() =>
    {
        if (!_passing.TryReplace(text)) _passing.Show(text);
    });

    /// <summary>
    /// The person has read of the movements of this stretch, so no line of theirs that still waits is said.
    /// </summary>
    public void Withdraw(DateTimeOffset from, DateTimeOffset until) =>
        _turns.Writer.TryWrite(() => _door.Withdraw(from, until));

    /// <summary>
    /// Whether an offer of a photo still stands: the screen took one, and no line of the person's has gone to the AI
    /// since. What the program says after it leaves it standing.
    /// </summary>
    public bool IsOfferStanding => _isOfferStanding;

    /// <summary>The newest offer of a photo the screen took, whatever was said since; none before the first.</summary>
    public ShownOffer? Offer => _offer;

    /// <summary>Says something that is no news of the sensors, under all that was said before it.</summary>
    /// <param name="text">The line.</param>
    /// <param name="offer">The photo it offers; none when it offers none.</param>
    /// <param name="news">What the watchman's line is about, for the log; none for a line of the program's.</param>
    /// <param name="head">The photo whose lines it belongs to; none when it stands alone.</param>
    public void Say(ChatText text, ShownOffer? offer, AwakeNews? news = null, PhotoHead? head = null) =>
        _turns.Writer.TryWrite(() =>
    {
        if (_away.LeavesOut(news, _door.CantHear)) return;

        // What stands above it is never put in other words from now on, or it would tell something newer than this.
        _last.LetGo();
        // A photo's own lines leave alone the sensors' line that still waits for a later photo.
        if (head is null) _notices.LetGo();
        if (head is null) _show(text);
        else _place.ShowOf(head, text);
        // Only once the screen took it, so a yes never means an offer the person couldn't see yet.
        if (offer is not null) (_offer, _isOfferStanding) = (offer, true);
        // Only now, since a screen that blocks may have kept it from the person for a while.
        if (news is not null) _words.WriteShown(news);
    });

    /// <summary>Says something of the program's own that offers no photo.</summary>
    public void SayBeside(string text) => Say(text, offer: null);

    /// <summary>
    /// Waits a moment until all that was said is given to the screen, for an answer to what a person has just typed.
    /// </summary>
    public void WaitUntilSaid() => Answer(() => { });

    /// <summary>Whoever keeps the photos opens one, and these lines have none.</summary>
    public bool TryShowPhoto(WhichPhoto which) => false;

    /// <summary>Nothing is told here that the AI doesn't get from whoever keeps it.</summary>
    public string PutToldBefore(string line) => line;

    /// <summary>These lines have no hold on the AI's tools.</summary>
    public bool TryKeepToEvents(bool only) => false;

    /// <inheritdoc />
    public void ForgetOffer() => _isOfferStanding = false;

    /// <inheritdoc />
    public void Quiet() => Answer(() =>
    {
        _place.Drop();
        _notices.LetGo();
        bool held = _last.IsWaiting();
        var (_, message) = _door.Quiet(held);
        // The answer stands where the lines stood that quiet stopped.
        string answer = AnswerOr(TypedUserText.Quiet);
        if (!held || !_last.TryReplace(answer))
        {
            // A line that only passes by and can't be seen yet gives its place to the answer.
            if (!_passing.TryReplace(answer)) _show(answer);
            if (held) message = _door.Rest();
        }

        _passing.LetGo();
        _last.LetGo();
        if (WordsOf(message) is { } still) _last.Show(still);
    });

    /// <inheritdoc />
    public void Listen() => Answer(() =>
    {
        var (lines, message) = _door.Listen();
        string answer = AnswerOr(TypedUserText.Listening);
        if (_lastWord is null && _door.CantHear is { } lost)
            answer = string.Join('\n', answer, LineWords.ForStillLost(lost));
        // The door knows what was said before as told now, so that text is never replaced any more.
        _last.LetGo();
        _show(answer);
        if (LineWords.Join([.. lines.Select(line => WordsOf(line)), WordsOf(message)]) is { } told) _last.Show(told);
    });

    /// <inheritdoc />
    public void SayEyeIsAway() => Answer(() => _show(string.Join(' ', MessageText.Format(TypedUserText.EyeAway),
        MessageText.Format(TypedUserText.TryAgain))));

    /// <inheritdoc />
    public void SayAnotherEye() => Answer(() => Take(new News(EyeNews.AnotherEye, _clock.GetUtcNow())));

    /// <summary>Ends it. A screen that hangs is left behind once the end had its time.</summary>
    public async ValueTask DisposeAsync()
    {
        _turns.Writer.TryComplete();
        await Task.WhenAny(_telling, Task.Delay(LongestWait));
    }

    /// <summary>Takes each turn in its order, and asks the door each second whether something is due.</summary>
    private async Task TellAsync()
    {
        try
        {
            await using var beat = _clock.CreateTimer(_ => AskForTime(), null, Beat, Beat);
            await foreach (var turn in _turns.Reader.ReadAllAsync())
                TakeTurn(turn);
            // Nothing a sensor noticed goes unsaid because the chat ends just then.
            TakeTurn(_place.Release);
        }
        catch (Exception fault)
        {
            // Nobody waits for this task until the end, so without a word nobody would know.
            _turns.Writer.TryComplete();
            TakeTurn(() => Take(new News(EyeNews.ListeningEnded, _clock.GetUtcNow())));
            _words.Write(LinesLogMessage.LinesEnded, fault);
        }
    }

    /// <summary>Has the door look at the time, once however many seconds went by behind a screen that blocks.</summary>
    private void AskForTime()
    {
        if (Interlocked.Exchange(ref _timeWaits, 1) == 0) _turns.Writer.TryWrite(PassTime);
    }

    /// <summary>Tells what time alone brings.</summary>
    private void PassTime()
    {
        Volatile.Write(ref _timeWaits, 0);
        if (_door.IsDue) Take(news: null);
    }

    /// <summary>Does one turn. Whatever goes wrong in it costs that turn alone.</summary>
    private void TakeTurn(Action turn)
    {
        try
        {
            turn();
        }
        catch (Exception fault)
        {
            _words.Write(LinesLogMessage.LineLost, fault);
        }
    }

    /// <summary>
    /// Takes a typed word's turn, and waits a moment for it, so its answer stands before the chat asks for the next
    /// line. A screen that blocks keeps nobody.
    /// </summary>
    private void Answer(Action turn) => new AnsweredTurn(_turns.Writer, TakeTurn, LongestWait).Take(turn);

    /// <summary>Asks the door about news, or about the time alone, and says what it lets through.</summary>
    private void Take(News? news)
    {
        bool held = _last.IsWaiting();
        var (line, message) = _door.Take(news, held);
        if (IsAwake) (line, message) = _notices.Take(line, message);
        if (line is { ComesLast: true }) _lastWord = line;
        if (_away.LeavesOut(line?.Kind)) line = null;

        string? said = WordsOf(line);
        string? gathered = WordsOf(message);
        // These never join a number, so they are texts of their own beside the one that may be replaced.
        if (line is not ({ ComesLast: true } or { Kind: EyeNews.PhotoOpened }))
        {
            var voice = LineWords.VoiceOf(line, message);
            var at = voice is ChatVoice.Sensor && gathered is null ? line?.LastAt ?? line?.When : null;
            var all = LineWords.Join([said, gathered]);
            SayLast(all is null ? null : new ChatText(all) { Voice = voice, NoticedAt = at }, held);
            return;
        }

        // The movement this photo is of was all that waited, and "used for" tells it.
        if (held && message is null && said is not null && _last.TryReplace(said))
        {
            _last.LetGo();
            return;
        }

        SayLast(gathered is null ? null : new ChatText(gathered) { Voice = LineWords.VoiceOf(null, message) }, held);
        if (said is not null) _show(new ChatText(said) { Voice = LineWords.VoiceOf(line, message: null) });
    }

    /// <summary>Says this in the place of the text that waits, or as a new one.</summary>
    private void SayLast(ChatText? text, bool held)
    {
        if (text is null || (held && _last.TryReplace(text))) return;

        // The person could see it just as we looked, so only what is new since then is left to say.
        if (held)
        {
            var rest = _door.Rest();
            text = WordsOf(rest) is { } left ? new ChatText(left) { Voice = LineWords.VoiceOf(null, rest) } : null;
        }

        if (text is not null) _last.Show(text);
    }

    /// <summary>The words of a line, as the Eye stands now.</summary>
    private string? WordsOf(News? line) => _words.For(line, eyeHeard: _door.CantHear is not EyeNews.EyeLost);

    /// <summary>The words of a message. While the AI is awake no movement is counted in it.</summary>
    private string? WordsOf(GatheredNews? message) =>
        _words.For(IsAwake ? AwakeNotices.LeaveOut(message) : message);

    /// <summary>What a typed word is answered with, unless something was said that makes that untrue.</summary>
    private string AnswerOr(TypedUserText usual) => _lastWord switch
    {
        { Kind: EyeNews.AnotherEye } => MessageText.Format(TypedUserText.ChatIsOver),
        { } ended when WordsOf(ended) is { } said => said,
        _ => MessageText.Format(_sensors is NoticingSensors.None ? TypedUserText.NoSensor : usual)
    };
}
