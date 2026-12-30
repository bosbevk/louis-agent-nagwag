using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Movements.Waking.Following.Beside;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;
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
/// <param name="brake">The day's brake, which stops the photos too.</param>
/// <param name="quiet">Whether the person asked for quiet.</param>
/// <param name="ending">The end of the chat.</param>
internal sealed class VisitFollower(AwakeParts parts, AwakeTeller teller, VisitBook visit, WakeLimits limits,
    TimeProvider clock, DayBrake brake, Quietness quiet, CancellationToken ending)
{
    /// <summary>What looks on while the AI answers.</summary>
    private readonly LooksBeside _beside = new(parts, teller, visit, brake, limits, clock, quiet, ending);

    /// <summary>The optional action reading, which uses this same turn's permissions and spending brake.</summary>
    private readonly VisitAction _action = new(parts, brake, limits, DoingLimits.Watch, clock);

    /// <summary>The turn as the looks beside it have it; none before it had a look of its own.</summary>
    private TurnBeside? _turn;

    /// <summary>What tells of the turn's look; none while that saw nothing.</summary>
    private StepTeller? _steps;

    /// <summary>Whether a look follows that no sensor asked for.</summary>
    private bool _isExtra;

    /// <summary>
    /// What a model was asked last. Once the turn is over it is done, or it is what was left behind and may still cost.
    /// </summary>
    public Task Running => Task.WhenAll(_running, _turn is null ? Task.CompletedTask : _beside.Running);

    private Task _running = Task.CompletedTask;

    /// <summary>Whether the turn's look showed something that has to be told and wasn't yet.</summary>
    public bool HasDue => _steps is { HasDue: true };

    /// <summary>One turn: a look, and the AI's own turn when that is needed.</summary>
    /// <param name="movementAt">When the movement began.</param>
    /// <param name="call">What the AI would be told, but for the look.</param>
    /// <param name="word">The room for the first word about the visit.</param>
    /// <param name="cost">What the turn costs so far.</param>
    /// <param name="stop">
    /// The stop of the turn, which also comes with quiet. A model that takes no notice of it is left behind.
    /// </param>
    public async Task FollowAsync(DateTimeOffset movementAt, WakeCall call, FirstWord word, ITurnCost cost,
        CancellationToken stop)
    {
        (_steps, _turn, _running) = (null, null, Task.CompletedTask);
        if (parts.Story is not { } story)
        {
            _running = parts.Host.WakeAsync(call, stop);
            await _running.WaitAsync(stop);
            return;
        }

        if (call.IsNewVisit) parts.Log.WriteLetGo(story.BeginVisit());
        _beside.Begin(story, call.IsNewVisit);
        var looking = story.LookAsync(() => parts.Log.Write(movementAt, AwakeLogMessage.FirstThinks),
            () => teller.Signs.Sensors is SensorsNow.Nothing, stop);
        _running = looking;
        if (await looking.WaitAsync(stop) is not { } look) return;

        parts.Log.WriteLook(movementAt, look);
        _turn = new TurnBeside(story, movementAt, call.Moved, cost,
            one => new StepTeller(parts, teller, visit, limits, clock, story.Room, one, word));
        var steps = _steps = _turn.TellerOf(look);
        var needsWords = _beside.TakeOwedWords() || look.NeedsWords;

        // Quiet may have come as the look ended, and then nobody is told or woken.
        stop.ThrowIfCancellationRequested();
        var waitsForWords = limits.WordsWithin > TimeSpan.Zero;
        if (!waitsForWords && needsWords) steps.TellDue(movementAt, call.Moved);
        var waitStarted = clock.GetTimestamp();
        Task<DoingReading?> actionRead = look.Seen.Seen is { } photo && !teller.Money.IsOutOfCredit
            ? _action.ReadAsync(story, photo, cost, stop)
            : Task.FromResult<DoingReading?>(null);
        _running = actionRead;
        var action = await actionRead;
        stop.ThrowIfCancellationRequested();
        if (!needsWords && action is null)
        {
            parts.Turn.TryConclude(Finding.NothingNew, "", stop);
            return;
        }

        var words = parts.Host.WakeAsync(call with { Looked = steps.TellTheAi(story.TellStory(), action) }, stop);
        _running = words;
        if (waitsForWords)
        {
            var wait = limits.ReadVisitActions ? limits.WordsWithin - clock.GetElapsedTime(waitStarted)
                : limits.WordsWithin;
            if (wait > TimeSpan.Zero) await WaitAwhileAsync(words, wait, stop);
            if (!words.IsCompleted && !stop.IsCancellationRequested) steps.TellDue(movementAt, call.Moved);
        }

        await _beside.LookWhileAsync(_turn, words, stop);
        await words.WaitAsync(stop);
    }

    /// <summary>The turn's end was told, and a look beside it that still ran is told of now.</summary>
    public Task FinishAsync() => _turn is { } turn ? _beside.FinishAsync(turn) : Task.CompletedTask;

    /// <summary>
    /// Whether another look has to follow at once, since the last one left somebody missed or in doubt, or the AI has
    /// yet to hear of something. When no sensor notices anything that is one look, and never one after the other.
    /// </summary>
    /// <param name="looked">Whether there was a look just now.</param>
    /// <param name="sensorsNotice">Whether a sensor notices something, so looks go on anyhow.</param>
    public bool TakeAnotherLook(bool looked, bool sensorsNotice)
    {
        var wasExtra = _isExtra;
        _isExtra = false;
        if (parts.Story is not { } story) return false;

        // With nothing to read them, the Eye takes no photos either.
        if (brake.IsReached || teller.Money.IsOutOfCredit) story.Pace.Rest();
        if (!looked || _steps is null) return false;
        if (sensorsNotice) return story.WantsAnother || _beside.OwesWords;

        return _isExtra = !wasExtra && (story.Room.MissesSomebody || _beside.OwesWords);
    }

    /// <summary>Tells how the turn ended. A turn that saw nothing is told as any other.</summary>
    public void TellEnd(DateTimeOffset movementAt, TurnEnd end, IReadOnlyList<Moved> moved, ModelRefusal? refused)
    {
        if (_steps is { } steps) steps.TellEnd(movementAt, end with { IsOlder = _beside.HasNews }, moved, refused);
        else teller.TellEnd(movementAt, end, moved, refused);
    }

    /// <summary>Waits until the AI has ended its turn, or until the program tells by itself.</summary>
    private async Task WaitAwhileAsync(Task words, TimeSpan wait, CancellationToken stop)
    {
        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop);
        await Task.WhenAny(words, Task.Delay(wait, clock, either.Token));
        await either.CancelAsync();
    }
}
