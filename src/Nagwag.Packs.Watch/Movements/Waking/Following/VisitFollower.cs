using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Waking.Calming;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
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
internal sealed class VisitFollower(AwakeParts parts, AwakeTeller teller, VisitBook visit, WakeLimits limits,
    TimeProvider clock)
{
    /// <summary>What tells of the turn's look; none while that saw nothing.</summary>
    private StepTeller? _steps;

    /// <summary>
    /// What a model was asked last. Once the turn is over it is done, or it is what was left behind and may still cost.
    /// </summary>
    public Task Running { get; private set; } = Task.CompletedTask;

    /// <summary>Whether the turn's look showed something that has to be told and wasn't yet.</summary>
    public bool HasDue => _steps is { HasDue: true };

    /// <summary>One turn: a look, and the AI's own turn when that is needed.</summary>
    /// <param name="movementAt">When the movement began.</param>
    /// <param name="call">What the AI would be told, but for the look.</param>
    /// <param name="word">The room for the first word about the visit.</param>
    /// <param name="stop">
    /// The stop of the turn, which also comes with quiet. A model that takes no notice of it is left behind.
    /// </param>
    public async Task FollowAsync(DateTimeOffset movementAt, WakeCall call, FirstWord word, CancellationToken stop)
    {
        (_steps, Running) = (null, Task.CompletedTask);
        if (parts.Story is not { } story)
        {
            Running = parts.Host.WakeAsync(call, stop);
            await Running.WaitAsync(stop);
            return;
        }

        if (call.IsNewVisit) story.BeginVisit();
        var looking = story.LookAsync(() => parts.Log.Write(movementAt, AwakeLogMessage.FirstThinks), stop);
        Running = looking;
        if (await looking.WaitAsync(stop) is not { } look) return;

        var steps = _steps = new StepTeller(parts, teller, visit, limits, story, look, word);
        if (!look.NeedsWords)
        {
            parts.Turn.TryConclude(Finding.NothingNew, "", stop);
            return;
        }

        // Quiet may have come as the look ended, and then nobody is told or woken.
        stop.ThrowIfCancellationRequested();
        var waitsForWords = limits.WordsWithin > TimeSpan.Zero;
        if (!waitsForWords) steps.TellDue(movementAt, call.Moved);
        var words = parts.Host.WakeAsync(call with { Looked = steps.TellTheAi() }, stop);
        Running = words;
        if (waitsForWords)
        {
            await WaitAwhileAsync(words, stop);
            if (!words.IsCompleted && !stop.IsCancellationRequested) steps.TellDue(movementAt, call.Moved);
        }

        await words.WaitAsync(stop);
    }

    /// <summary>
    /// Tells how the turn ended. A turn that saw nothing is told as any other. What calms in the AI's words is taken
    /// out first while something is open, so its own notes don't hold that either.
    /// </summary>
    public void TellEnd(DateTimeOffset movementAt, TurnEnd end, IReadOnlyList<Moved> moved, ModelRefusal? refused)
    {
        _steps?.TakeAnswered(end.AnsweredThings);
        var getsUp = end.Finding is Finding.SomethingNew or Finding.CannotTell &&
                     (end.GetUp || CalmWords.TellToGetUp(end.Answer));
        var open = parts.Story?.Open;
        var (told, mayHaveLostNews) = getsUp || open is { IsOpen: true }
            ? TakeOutCalm(movementAt, end)
            : (end, false);
        var before = teller.Before;
        if (_steps is { } steps) steps.TellEnd(movementAt, told, moved, refused, mayHaveLostNews);
        else teller.TellEnd(movementAt, told, moved, refused);
        // Only what the person read is open. Every line of the AI's is a new note, also one in the same words.
        if (getsUp && !ReferenceEquals(teller.Before, before)) open?.NoteToldToGetUp();
    }

    /// <summary>
    /// The end without calming words, and whether news may have gone with them. When there were no others it found
    /// nothing new, but one that couldn't tell stays that.
    /// </summary>
    private (TurnEnd End, bool MayHaveLostNews) TakeOutCalm(DateTimeOffset movementAt, TurnEnd end)
    {
        var cut = CalmWords.TakeOut(end.Answer);
        if (!cut.WasCut || end.Finding is Finding.NothingNew or null) return (end, false);

        parts.Log.WriteCalmCut(movementAt, cut.MayHaveLostNews);
        var isEmpty = cut.Said.Length == 0 && end.Finding is Finding.SomethingNew;
        return (end with
        {
            Finding = isEmpty ? Finding.NothingNew : end.Finding,
            Answer = cut.Said,
            GetUp = end.GetUp && cut.Said.Length > 0
        }, cut.MayHaveLostNews);
    }

    /// <summary>Waits until the AI has ended its turn, or until the program tells by itself.</summary>
    private async Task WaitAwhileAsync(Task words, CancellationToken stop)
    {
        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop);
        await Task.WhenAny(words, Task.Delay(limits.WordsWithin, clock, either.Token));
        await either.CancelAsync();
    }
}
