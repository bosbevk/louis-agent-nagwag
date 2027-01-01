using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Beside;

/// <summary>
/// Looks on while the AI answers about an older photo: the newest photo is read, and what has to be told of it is told
/// at once in the program's own words. The AI hears of the rest in its next turn.
/// </summary>
/// <remarks>
/// The waking's one loop runs all of it but the reading itself, so nothing here is held against the visit while the
/// turn's end is told. What a reading beside costs is counted for the turn it runs beside.
/// </remarks>
/// <param name="parts">What the waking works with.</param>
/// <param name="teller">What tells the person, and knows what the sensors say.</param>
/// <param name="visit">The visit that goes on.</param>
/// <param name="limits">How long one reading may take.</param>
/// <param name="clock">The time.</param>
/// <param name="quiet">Whether the person asked for quiet.</param>
/// <param name="ending">The end of the chat.</param>
internal sealed class LooksBeside(AwakeParts parts, AwakeTeller teller, VisitBook visit, WakeLimits limits,
    TimeProvider clock, Quietness quiet, CancellationToken ending)
{
    /// <summary>
    /// How often it looks whether photos come again, while none do. It is no setting, since it only says how soon after
    /// the sensors' sign somebody is looked at.
    /// </summary>
    private static readonly TimeSpan LookAgainEvery = TimeSpan.FromSeconds(1);

    /// <summary>The reading that was still on its way when the AI had ended.</summary>
    private Task<AskedPhoto>? _reading;

    private FollowedLook? _newest;
    private int _quietChanges;
    private bool _owesWords;

    /// <summary>Whether a look beside this turn showed anything new, so the AI's words are about before.</summary>
    public bool HasNews { get; private set; }

    /// <summary>Whether the newest look beside this turn has nobody left, after one that showed somebody go.</summary>
    public bool SawThemGone { get; private set; }

    /// <summary>Whether the AI has yet to hear of something that a look beside its last turn showed.</summary>
    public bool OwesWords => _owesWords;

    /// <summary>A turn begins, and photos follow its own for as long as a sensor notices something.</summary>
    public void Begin(StoryLook story, bool isNewVisit)
    {
        (_reading, _newest, HasNews, SawThemGone) = (null, null, false, false);
        if (isNewVisit) _owesWords = false;
        _quietChanges = quiet.Changes;
        var changes = _quietChanges;
        story.Pace.Begin(() => new(parts.Hold, () => changes != quiet.Changes), () => SensorsNotice, quiet.Hushed,
            ending);
    }

    /// <summary>The AI is woken now, and hears of everything until here. Whether it had to be.</summary>
    public bool TakeOwedWords()
    {
        var owes = _owesWords;
        _owesWords = false;
        return owes;
    }

    /// <summary>
    /// Looks at one photo after the other until the AI has ended, or nobody may look any more. A photo that doesn't
    /// come, or can't be read, costs a short rest and never the watching.
    /// </summary>
    /// <param name="turn">The turn the AI is in.</param>
    /// <param name="words">The AI's own work.</param>
    /// <param name="stop">The stop of the turn. A reading that runs by then isn't lost with it.</param>
    public async Task LookWhileAsync(TurnBeside turn, Task words, CancellationToken stop)
    {
        var pace = turn.Story.Pace;
        while (!words.IsCompleted && pace.IsOn)
        {
            pace.TryGoOn();
            var photo = await WaitForPhotoAsync(pace, words, stop);
            if (words.IsCompleted) return;
            if (photo is null)
            {
                await RestAsync(LookAgainEvery, words, stop);
                continue;
            }

            _reading = ReadAsync(turn, photo);
            await Task.WhenAny(words, _reading).WaitAsync(stop);
            if (!_reading.IsCompleted || await TellAsync(turn) is not { } rest) return;
            if (rest > TimeSpan.Zero) await RestAsync(rest, words, stop);
        }
    }

    /// <summary>The newest photo nobody read, or the next; none once the AI has ended, or while none come.</summary>
    private static async Task<EyePhoto?> WaitForPhotoAsync(PhotoPace pace, Task words, CancellationToken stop)
    {
        using var over = CancellationTokenSource.CreateLinkedTokenSource(stop);
        var coming = pace.WaitForNextAsync(over.Token);
        await Task.WhenAny(words, coming).WaitAsync(stop);
        // One that comes later is there for the next look.
        var photo = coming.IsCompletedSuccessfully ? await coming : null;
        await over.CancelAsync();
        return photo;
    }

    /// <summary>Waits this long, or until the AI has ended.</summary>
    private async Task RestAsync(TimeSpan rest, Task words, CancellationToken stop)
    {
        using var over = CancellationTokenSource.CreateLinkedTokenSource(stop);
        await Task.WhenAny(words, Task.Delay(rest, clock, over.Token)).WaitAsync(stop);
        await over.CancelAsync();
    }

    /// <summary>
    /// The turn's end was told. A reading that still ran is waited for, since it is paid for and may show somebody new,
    /// and from here on the newest photo is the one to go by.
    /// </summary>
    public async Task FinishAsync(TurnBeside turn)
    {
        await TellAsync(turn);
        if (_newest is { } newest && quiet.Changes == _quietChanges) NoteSeen(newest);
    }

    private bool SensorsNotice => teller.Signs.Sensors is SensorsNow.Notices;

    /// <summary>Has a model read the photo, for as long as one turn may take.</summary>
    private async Task<AskedPhoto> ReadAsync(TurnBeside turn, EyePhoto photo)
    {
        using var over = new CancellationTokenSource(limits.TurnTime, clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(over.Token, quiet.Hushed, ending);
        // A question of the AI's may be with the reader, and then this photo has the next turn.
        var reading = parts.Turn.Readings.ReadAsync(AwakeTurn.ForANewPhoto, () => turn.Story.ReadAsync(photo,
            () => parts.Log.Write(turn.MovementAt, AwakeLogMessage.FirstThinks), either.Token), either.Token);
        return await reading.WaitAsync(either.Token);
    }

    /// <summary>
    /// Holds what was read against the visit, and tells what has to be told. Gives how long to rest before the next
    /// photo, which is longer after one that came to nothing, and none when nobody may look any more. What is wrong the
    /// next turn says, which has a look of its own.
    /// </summary>
    private async Task<TimeSpan?> TellAsync(TurnBeside turn)
    {
        if (_reading is not { } reading) return null;

        _reading = null;
        try
        {
            var asked = await reading;
            if (quiet.Changes != _quietChanges) return null;

            var look = turn.Story.Take(asked, teller.Signs.Sensors is SensorsNow.Nothing);
            _newest = look;
            parts.Log.WriteLook(turn.MovementAt, look);
            parts.Log.WritePhoto(turn.MovementAt, look.Seen);
            if (look.HasNews) (HasNews, _owesWords) = (true, true);
            SawThemGone = look.InRoom is { People.Count: 0, MissesSomebody: false } && (SawThemGone ||
                look.InRoom.Untold.Any(step => step is { Kind: StepKind.AllGone } or
                { IsOfAPerson: true, Kind: StepKind.Left or StepKind.LostSight }));
            turn.TellerOf(look).TellDue(turn.MovementAt, turn.Moved);
            teller.Maybe.TellDue();
            NoteSeen(look);
            return TimeSpan.Zero;
        }
        catch (Exception fault)
        {
            ending.ThrowIfCancellationRequested();
            if (quiet.Changes != _quietChanges) return null;

            turn.Story.NoteFailed();
            parts.Log.WriteFault(turn.MovementAt, fault);
            return fault is ReadingFailedException { Why: ReadingFailure.NoCredit } ? null : WakeLimits.AfterAFailure;
        }
    }

    /// <summary>What this photo shows is how it is now, for the short lines and for who comes next.</summary>
    private void NoteSeen(FollowedLook look)
    {
        visit.NotePhoto();
        visit.NoteSeen(look.Seen.Reading!.People);
        teller.Signs.NoteLooked(look.Seen with
        {
            MissesSomebody = look.InRoom.MissesSomebody,
            IsEmptyToTheFinder = look.IsEmptyToTheFinder
        });
    }
}
