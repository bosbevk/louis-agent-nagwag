using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;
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

    /// <summary>Whether a look follows that no sensor asked for.</summary>
    private bool _isExtra;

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
        var looking = story.LookAsync(() => parts.Log.Write(movementAt, AwakeLogMessage.FirstThinks),
            () => teller.Signs.Sensors is SensorsNow.Nothing, stop);
        Running = looking;
        if (await looking.WaitAsync(stop) is not { } look) return;

        var steps = _steps = new StepTeller(parts, teller, visit, limits, clock, story.Room, look, word);
        if (!look.NeedsWords)
        {
            parts.Turn.TryConclude(Finding.NothingNew, "", stop);
            return;
        }

        // Quiet may have come as the look ended, and then nobody is told or woken.
        stop.ThrowIfCancellationRequested();
        var waitsForWords = limits.WordsWithin > TimeSpan.Zero;
        if (!waitsForWords) steps.TellDue(movementAt, call.Moved);
        var words = parts.Host.WakeAsync(call with { Looked = steps.TellTheAi(story.TellStory()) }, stop);
        Running = words;
        if (waitsForWords)
        {
            await WaitAwhileAsync(words, stop);
            if (!words.IsCompleted && !stop.IsCancellationRequested) steps.TellDue(movementAt, call.Moved);
        }

        await words.WaitAsync(stop);
    }

    /// <summary>
    /// Whether another look has to follow at once, since the last one left somebody missed or in doubt. When no sensor
    /// notices anything that is one look for whoever is missed, and never one after the other.
    /// </summary>
    /// <param name="looked">Whether there was a look just now.</param>
    /// <param name="sensorsNotice">Whether a sensor notices something, so looks go on anyhow.</param>
    public bool TakeAnotherLook(bool looked, bool sensorsNotice)
    {
        var wasExtra = _isExtra;
        _isExtra = false;
        if (!looked || _steps is null || parts.Story is not { } story) return false;
        if (sensorsNotice) return story.WantsAnother;

        return _isExtra = !wasExtra && story.Room.MissesSomebody;
    }

    /// <summary>Tells how the turn ended. A turn that saw nothing is told as any other.</summary>
    public void TellEnd(DateTimeOffset movementAt, TurnEnd end, IReadOnlyList<Moved> moved, ModelRefusal? refused)
    {
        if (_steps is { } steps) steps.TellEnd(movementAt, end, moved, refused);
        else teller.TellEnd(movementAt, end, moved, refused);
    }

    /// <summary>Waits until the AI has ended its turn, or until the program tells by itself.</summary>
    private async Task WaitAwhileAsync(Task words, CancellationToken stop)
    {
        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop);
        await Task.WhenAny(words, Task.Delay(limits.WordsWithin, clock, either.Token));
        await either.CancelAsync();
    }
}
