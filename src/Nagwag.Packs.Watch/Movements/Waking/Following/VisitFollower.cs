using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Movements.Waking.Following.Beside;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Before;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Movements.Waking.Following;

/// <summary>
/// Follows a visit look by look. The program looks by itself, code says what is new, and the AI is woken only when
/// there is something it may have to tell. What has to be told never waits for it for long, and is never lost with it.
/// </summary>
/// <param name="parts">What the waking works with. With no story in it the AI is woken each time.</param>
/// <param name="teller">What tells the AI's own words.</param>
/// <param name="visit">The visit that goes on.</param>
/// <param name="limits">How long the program waits for the AI's words.</param>
/// <param name="clock">The time.</param>
/// <param name="quiet">Whether the person asked for quiet.</param>
/// <param name="notices">What was noticed, which says whether something moved anew.</param>
/// <param name="ending">The end of the chat.</param>
internal sealed class VisitFollower(AwakeParts parts, AwakeTeller teller, VisitBook visit, WakeLimits limits,
    TimeProvider clock, Quietness quiet, HeardNotices notices, CancellationToken ending)
{
    /// <summary>What looks on while the AI answers.</summary>
    private LooksBeside Beside =>
        field ??= new LooksBeside(parts, Action.News, teller, visit, limits, clock, quiet, ending);

    /// <summary>What the person last read of everybody in the visit.</summary>
    private readonly LastTold _last = new();

    /// <summary>
    /// The optional action reading. A burst reads through this same one, so a request the provider doesn't take is
    /// learned once.
    /// </summary>
    public VisitAction Action { get; } = new(parts, limits, DoingLimits.Watch, clock);

    /// <summary>The turn as the looks beside it have it; none before it had a look of its own.</summary>
    private TurnBeside? _turn;

    /// <summary>What tells of the turn's look; none while that saw nothing.</summary>
    private StepTeller? _steps;

    /// <summary>Whether a look follows that no sensor asked for.</summary>
    private bool _isExtra;

    /// <summary>Whether the turn's look showed something that has to be told and wasn't yet.</summary>
    public bool HasDue => _steps is { HasDue: true };

    /// <summary>Whether the turn's photo showed nobody and nothing new, so the AI wasn't woken for it.</summary>
    public bool SawNothing { get; private set; }

    /// <summary>The photo of the last look when nobody was in it; none after any other look.</summary>
    private EyePhoto? _empty;

    /// <summary>Whether the last look showed nobody and the finder has somebody in a newer photo.</summary>
    public bool OwesSomebodyALook => _empty is { } photo && parts.Story?.Judge?.SeesSomebodySince(photo) is true;

    /// <summary>
    /// Whether the sets of photos say enough for now: the last turn had a look, and the finder has nobody new since.
    /// </summary>
    public bool LeavesItToTheSets => _turn is not null && parts.Story is { } story &&
        Beside.NewestRead is { } newest && !Newcomers.HasOne(story, newest);

    /// <summary>One turn: a look, and the AI's own turn when that is needed.</summary>
    /// <param name="movementAt">When the movement began.</param>
    /// <param name="call">What the AI would be told, but for the look.</param>
    /// <param name="word">The room for the first word about the visit.</param>
    /// <param name="stop">
    /// The stop of the turn, which also comes with quiet. A model that takes no notice of it is left behind.
    /// </param>
    public async Task FollowAsync(DateTimeOffset movementAt, WakeCall call, FirstWord word, CancellationToken stop)
    {
        (_steps, _turn, _empty, SawNothing) = (null, null, null, false);
        if (parts.Story is not { } story)
        {
            await parts.Host.WakeAsync(call, stop).WaitAsync(stop);
            return;
        }

        if (call.IsNewVisit)
        {
            teller.Maybe.EndVisit();
            _last.Clear();
            parts.Log.WriteLetGo(story.BeginVisit());
        }

        Beside.Begin(story, call.IsNewVisit);
        // Whoever isn't in a photo of a quiet moment has gone, also when somebody else moves while it is read.
        var wasQuiet = visit.WasByItself && teller.Signs.Sensors is SensorsNow.Nothing;
        var looking = story.LookAsync(() => parts.Log.Write(movementAt, AwakeLogMessage.FirstThinks),
            TakePacketsFirst, stop);
        if (await looking.WaitAsync(stop) is not { } look) return;

        parts.Log.WriteLook(movementAt, look);
        Beside.NoteLook(look);
        NoteEmpty(look);
        _turn = new TurnBeside(story, movementAt, call.Moved,
            one => new StepTeller(parts, teller, visit, limits, clock, story.Room, one, word, _last));
        var steps = _steps = _turn.TellerOf(look);
        var needsWords = Beside.TakeOwedWords() || look.NeedsWords;

        // Quiet may have come as the look ended, and then nobody is told or woken.
        stop.ThrowIfCancellationRequested();
        var waitsForWords = limits.WordsWithin > TimeSpan.Zero;
        var tellsAtOnce = !waitsForWords || steps.HasWarning || look.InRoom.Untold.Any(step => step.IsAWayOut);
        if (needsWords && tellsAtOnce) steps.TellDue(movementAt, call.Moved);
        if (look.Hands is { } hands)
        {
            // The person reads that somebody is there by now, and a warning comes right behind that.
            look = await story.TakeHandsAsync(look, hands, stop);
            stop.ThrowIfCancellationRequested();
            steps.SeeCloser(look);
            Beside.NoteLook(look);
            steps.TellDue(movementAt, call.Moved);
        }

        var waitStarted = clock.GetTimestamp();
        // With nobody sure in the photo, no words about what somebody does go to the AI.
        var action = look is { HoldsPeople: true, Seen.Seen: { } photo } && !teller.Money.IsOutOfCredit
            ? await Action.ReadAsync(story, photo, stop)
            : null;
        stop.ThrowIfCancellationRequested();
        if (!needsWords && action is null)
        {
            SawNothing = look.ShowsNothing;
            parts.Turn.TryConclude(Finding.NothingNew, "", stop);
            return;
        }

        using var writing = CancellationTokenSource.CreateLinkedTokenSource(stop);
        var words = parts.Host.WakeAsync(steps.TellTheAi(call, action), writing.Token);
        if (waitsForWords)
        {
            var wait = limits.ReadVisitActions ? limits.WordsWithin - clock.GetElapsedTime(waitStarted)
                : limits.WordsWithin;
            if (wait > TimeSpan.Zero) await WaitAwhileAsync(story, words, wait, stop);
            if (!words.IsCompleted && !stop.IsCancellationRequested) steps.TellDue(movementAt, call.Moved);
        }

        await Beside.LookWhileAsync(_turn, words, MakeWayAsync, stop);
        try
        {
            await words.WaitAsync(writing.Token);
        }
        catch (OperationCanceledException) when (writing.IsCancellationRequested && !stop.IsCancellationRequested)
        {
            // It was called off, and what it had to tell the program told.
            parts.Turn.TryConclude(Finding.NothingNew, "", stop);
        }

        // Somebody new goes before words that are only about who went. The program tells of that one first.
        async Task<bool> MakeWayAsync()
        {
            if (!Newcomers.MayMakeWay(look)) return false;

            steps.TellDue(movementAt, call.Moved);
            await writing.CancelAsync();
            return true;
        }

        // Asked once the photo is read, and right before the visit takes it in, since packets saw what was before it.
        bool TakePacketsFirst()
        {
            // This look may show that somebody is gone, and then it is known which way.
            Beside.TakeWays(story);
            Beside.TakePackets(story, movementAt);
            // Two photos of nobody bear it out too, for a sensor may hear the next one who comes.
            return wasQuiet || teller.Signs.Sensors is SensorsNow.Nothing || Beside.SeesThemGone(story);
        }
    }

    /// <summary>Between two turns, tells at once what packets saw that has to be told.</summary>
    public void TellPackets()
    {
        if (_turn is { } turn) Beside.TellPackets(turn);
    }

    /// <summary>The turn's end was told, and a look beside it that still ran is told of now.</summary>
    public async Task FinishAsync()
    {
        if (_turn is not { } turn) return;

        await Beside.FinishAsync(turn);
        if (Beside.Newest is { } newest) NoteEmpty(newest);
    }

    private void NoteEmpty(FollowedLook look) => _empty = look.IsEmptyToBoth ? look.Seen.Seen : null;

    /// <summary>
    /// Whether another look has to follow at once, since the last one left something open, or the AI has yet to hear of
    /// something. When no sensor notices anything that is one look, and never one after the other.
    /// </summary>
    /// <param name="looked">Whether there was a look just now.</param>
    /// <param name="sensorsNotice">Whether a sensor notices something, so looks go on anyhow.</param>
    public bool TakeAnotherLook(bool looked, bool sensorsNotice)
    {
        var wasExtra = _isExtra;
        _isExtra = false;
        if (parts.Story is not { } story) return false;

        // With nothing to read them, the Eye takes no photos either.
        if (teller.Money.IsOutOfCredit) story.Pace.Rest();
        if (!looked || _steps is null) return false;
        if (sensorsNotice) return story.WantsAnother || Beside.OwesWords;

        return _isExtra = !wasExtra && (story.OwesALook || Beside.OwesWords);
    }

    /// <summary>While the looks by themselves pause, the Eye takes no photos in between.</summary>
    public void PauseWithTheLooks()
    {
        if (visit.IsPausing) parts.Story?.Pace.Pause();
    }

    /// <summary>Tells how the turn ended. A turn that saw nothing is told as any other.</summary>
    public void TellEnd(DateTimeOffset movementAt, TurnEnd end, IReadOnlyList<Moved> moved, ModelRefusal? refused)
    {
        // Not every Eye says when it took a photo, and then what moved before the turn says enough.
        var lookedAt = moved.Select(one => one.At).Append(end.Seen?.TakenAt ?? default).Max();
        var hasMoved = notices.HasMovedSince(lookedAt);
        var older = end with
        {
            IsOlder = hasMoved || Beside.HasNews,
            IsPast = hasMoved || Beside.HasTold
        };
        if (_steps is { } steps) steps.TellEnd(movementAt, older, moved, refused);
        else teller.TellEnd(movementAt, end, moved, refused);
        teller.Maybe.TellDue();
    }

    /// <summary>
    /// Waits until the AI has ended its turn, or until the program tells by itself, which it does at once when somebody
    /// new comes.
    /// </summary>
    private async Task WaitAwhileAsync(StoryLook story, Task words, TimeSpan wait, CancellationToken stop)
    {
        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop);
        await Task.WhenAny(words, Task.Delay(wait, clock, either.Token),
            Beside.WaitForANewcomerAsync(story, either.Token));
        await either.CancelAsync();
    }
}
