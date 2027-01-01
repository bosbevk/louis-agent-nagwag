using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Waking.Following.News;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Turns;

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
/// <param name="news">What the packets saw, which is taken in between the looks.</param>
/// <param name="teller">What tells the person, and knows what the sensors say.</param>
/// <param name="visit">The visit that goes on.</param>
/// <param name="limits">How long one reading may take.</param>
/// <param name="clock">The time.</param>
/// <param name="quiet">Whether the person asked for quiet.</param>
/// <param name="ending">The end of the chat.</param>
internal sealed class LooksBeside(AwakeParts parts, PacketNewsBox news, AwakeTeller teller, VisitBook visit,
    WakeLimits limits, TimeProvider clock, Quietness quiet, CancellationToken ending)
{
    /// <summary>
    /// How often it looks whether photos come again, while none do. It is no setting, since it only says how soon after
    /// the sensors' sign somebody is looked at.
    /// </summary>
    private static readonly TimeSpan LookAgainEvery = TimeSpan.FromSeconds(1);

    /// <summary>
    /// A walk that ended longer ago than this is told to nobody. It is this long since a slow first look comes late.
    /// </summary>
    private static readonly TimeSpan OldestWalk = TimeSpan.FromSeconds(30);

    /// <summary>The reading that was still on its way when the AI had ended.</summary>
    private Task<AskedPhoto>? _reading;

    private FollowedLook? _newest;

    /// <summary>The last look the visit took in, a turn's own and a packet's too; none before the first.</summary>
    private FollowedLook? _last;

    /// <summary>The turn's own look; none before it.</summary>
    private FollowedLook? _own;

    private readonly WhoWent _went = new(parts, new SeenNow(visit, teller));
    private readonly SeenNow _seen = new(visit, teller);
    private int _quietChanges;
    private bool _owesWords;

    /// <summary>Whether a look beside this turn showed anything new, so the AI's words are about before.</summary>
    public bool HasNews { get; private set; }

    /// <summary>Whether the person was told of a look beside this turn, so they know more by now than the AI.</summary>
    public bool HasTold { get; private set; }

    /// <summary>Whether the AI has yet to hear of something that a look beside its last turn showed.</summary>
    public bool OwesWords => _owesWords;

    /// <summary>A turn begins, and photos follow its own for as long as a sensor notices something.</summary>
    public void Begin(StoryLook story, bool isNewVisit)
    {
        (_reading, _newest, _own, HasNews, HasTold) = (null, null, null, false, false);
        if (isNewVisit) (_owesWords, _last) = (false, null);
        if (story.Judge is { } judge) judge.Looked = news.Ring;
        _quietChanges = quiet.Changes;
        var changes = _quietChanges;
        story.Pace.Begin(() => new(parts.Hold, () => changes != quiet.Changes), () => SensorsNotice, quiet.Hushed,
            ending);
    }

    /// <summary>The visit took in the turn's own look.</summary>
    public void NoteLook(FollowedLook look) => _last = _own = look;

    /// <summary>The newest look beside this turn; none while there was none.</summary>
    public FollowedLook? Newest => _newest;

    /// <summary>Done once the person finder has somebody who may not have been in the newest look.</summary>
    public async Task<EyePhoto> WaitForANewcomerAsync(StoryLook story, CancellationToken stop) =>
        await Newcomers.WaitAsync(story, NewestRead ?? throw new InvalidOperationException("No look yet."), stop);

    /// <summary>The newest look a model had in this turn, which no packet's counts as; none before the first.</summary>
    public FollowedLook? NewestRead => _newest ?? _own;

    /// <summary>
    /// Takes in what the packets and the person finder saw since, and tells at once what has to be. The AI hears of the
    /// rest in its turn.
    /// </summary>
    public void TellPackets(TurnBeside turn)
    {
        // Before the packets, which may show that somebody is gone, and after them, for whom they show first.
        var way = TakeWays(turn.Story);
        var look = TakePackets(turn.Story, turn.MovementAt);
        HasNews |= look is { HasNews: true };
        var went = _went.Take(turn, Standing);
        if (went is not null) _last = _newest = went;
        look = TakeWays(turn.Story) ?? went ?? look ?? way;
        if (look is null) return;

        var steps = turn.TellerOf(look);
        steps.TellDue(turn.MovementAt, turn.Moved);
        // Words of the AI's about them are about before by now.
        if (went is not null) (HasNews, HasTold) = (true, HasTold || steps.HasTold);
    }

    /// <summary>Whether the person finder shows by now that whoever the last look had is gone.</summary>
    public bool SeesThemGone(StoryLook story) => WhoWent.IsSeen(story, _last);

    /// <summary>The last look, unless the person asked for quiet since.</summary>
    private FollowedLook? Standing => quiet.IsNow || quiet.Changes != _quietChanges ? null : _last;

    /// <summary>
    /// The last look with what is new of which way somebody went; none when nothing is. The boxes say that alone, so no
    /// model is asked and none is believed.
    /// </summary>
    public FollowedLook? TakeWays(StoryLook story)
    {
        if (Standing is not { } last || story.Judge is not { } judge) return null;

        var untold = story.Room.Ways.Take(judge.FindWays(), clock.GetUtcNow() - OldestWalk);
        return untold is null ? null : _last = last with { InRoom = last.InRoom with { Untold = untold } };
    }

    /// <summary>
    /// Holds what the packets saw against the visit, and gives the newest of it. What was seen before quiet, in
    /// another visit or before the last look is let go. A look that is newer has to be taken in after it.
    /// </summary>
    public FollowedLook? TakePackets(StoryLook story, DateTimeOffset movementAt)
    {
        FollowedLook? newest = null;
        foreach (var one in news.TakeAll())
        {
            if (quiet.IsNow || (one.QuietChanges is { } changes && changes != quiet.Changes)) continue;
            if (_last is not { } last || !ReferenceEquals(one.Visit, story.Judge?.Visit)) continue;
            if (PacketLook.Make(last, one, parts.People.List(), story.Room.ListOthers()) is not { } asked) continue;

            _last = newest = story.Take(asked, isQuiet: false);
            parts.Log.WriteLook(movementAt, newest);
            _owesWords |= newest.HasNews;
        }

        return newest;
    }

    /// <summary>Waits for this or for the AI, and takes in what packets see meanwhile.</summary>
    private async Task WaitForAsync(Task coming, TurnBeside turn, Task words, CancellationToken stop)
    {
        while (!coming.IsCompleted && !words.IsCompleted)
        {
            await Task.WhenAny(words, coming, news.Arrival).WaitAsync(stop);
            TellPackets(turn);
        }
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
    /// come, or can't be read, costs a short rest and never the watching. With no such photos it looks at whoever the
    /// person finder sees come.
    /// </summary>
    /// <param name="turn">The turn the AI is in.</param>
    /// <param name="words">The AI's own work.</param>
    /// <param name="makeWay">Calls the AI off when its turn may make way for somebody new. Whether it did.</param>
    /// <param name="stop">The stop of the turn. A reading that runs by then isn't lost with it.</param>
    public async Task LookWhileAsync(TurnBeside turn, Task words, Func<Task<bool>> makeWay, CancellationToken stop)
    {
        // They may have walked before anybody knew who they are.
        if (!words.IsCompleted) TellPackets(turn);
        var pace = turn.Story.Pace;
        if (!pace.IsOn) await LookAtNewcomersAsync(turn, words, makeWay, stop);
        while (!words.IsCompleted && pace.IsOn)
        {
            pace.TryGoOn();
            var photo = await WaitForPhotoAsync(turn, words, stop);
            if (words.IsCompleted) return;
            if (photo is null)
            {
                await RestAsync(LookAgainEvery, turn, words, stop);
                continue;
            }

            _reading = ReadAsync(turn, photo);
            await WaitForAsync(_reading, turn, words, stop);
            if (!_reading.IsCompleted || await TellAsync(turn) is not { } rest) return;
            if (rest > TimeSpan.Zero) await RestAsync(rest, turn, words, stop);
        }

        // Once the sensors are quiet nothing more is looked at, and the walk out of the picture is told all the same.
        await WaitForAsync(words, turn, words, stop);
    }

    /// <summary>
    /// Looks at each who comes until the AI has ended. What that look asks goes before the next question of the AI's.
    /// </summary>
    private async Task LookAtNewcomersAsync(TurnBeside turn, Task words, Func<Task<bool>> makeWay,
        CancellationToken stop)
    {
        while (!words.IsCompleted && !teller.Money.IsOutOfCredit)
        {
            using var over = CancellationTokenSource.CreateLinkedTokenSource(stop);
            var coming = WaitForANewcomerAsync(turn.Story, over.Token);
            await WaitForAsync(coming, turn, words, stop);
            var photo = coming.IsCompletedSuccessfully ? await coming : null;
            if (photo is null)
            {
                await over.CancelAsync();
                return;
            }

            turn.Story.Pace.NoteTaken(photo);
            _reading = FirstInLine.RunAsync(() => ReadAsync(turn, photo));
            // Once the AI is called off, only this look is waited for.
            var until = await makeWay() ? Task.Delay(Timeout.InfiniteTimeSpan, over.Token) : words;
            await WaitForAsync(_reading, turn, until, stop);
            await over.CancelAsync();
            if (!_reading.IsCompleted || await TellAsync(turn) is not { } rest) return;
            if (rest > TimeSpan.Zero) await RestAsync(rest, turn, words, stop);
        }
    }

    /// <summary>The newest photo nobody read, or the next; none once the AI has ended, or while none come.</summary>
    private async Task<EyePhoto?> WaitForPhotoAsync(TurnBeside turn, Task words, CancellationToken stop)
    {
        using var over = CancellationTokenSource.CreateLinkedTokenSource(stop);
        var coming = turn.Story.Pace.WaitForNextAsync(over.Token);
        await WaitForAsync(coming, turn, words, stop);
        // One that comes later is there for the next look.
        var photo = coming.IsCompletedSuccessfully ? await coming : null;
        await over.CancelAsync();
        return photo;
    }

    /// <summary>Waits this long, or until the AI has ended.</summary>
    private async Task RestAsync(TimeSpan rest, TurnBeside turn, Task words, CancellationToken stop)
    {
        using var over = CancellationTokenSource.CreateLinkedTokenSource(stop);
        await WaitForAsync(Task.Delay(rest, clock, over.Token), turn, words, stop);
        await over.CancelAsync();
    }

    /// <summary>
    /// The turn's end was told. A reading that still ran is waited for, since it is paid for and may show somebody new,
    /// and from here on the newest photo is the one to go by.
    /// </summary>
    public async Task FinishAsync(TurnBeside turn)
    {
        await TellAsync(turn);
        TellPackets(turn);
        if (_newest is { } newest && quiet.Changes == _quietChanges) _seen.Note(newest);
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

            TellPackets(turn);
            // They went while it was read, and it may not bring them back.
            if (_went.IsOnlyOfThem(turn.Story, asked)) return TimeSpan.Zero;

            var look = turn.Story.Take(asked, teller.Signs.Sensors is SensorsNow.Nothing);
            _last = _newest = look;
            parts.Log.WriteLook(turn.MovementAt, look);
            parts.Log.WritePhoto(turn.MovementAt, look.Seen);
            if (look.HasNews) (HasNews, _owesWords) = (true, true);
            var steps = turn.TellerOf(look);
            steps.TellDue(turn.MovementAt, turn.Moved);
            HasTold |= steps.HasTold;
            teller.Maybe.TellDue();
            _seen.Note(look);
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
}
