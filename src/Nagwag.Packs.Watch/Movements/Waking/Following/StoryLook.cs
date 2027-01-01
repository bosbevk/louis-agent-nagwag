using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Pictured;
using Nagwag.Packs.Watch.Movements.Waking.Following.Hands;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks;
using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Reading.Efforts;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;
using Nagwag.Packs.Watch.Reading.Turns;

namespace Nagwag.Packs.Watch.Movements.Waking.Following;

/// <summary>
/// A look the program begins by itself: the turn's one photo, read in the short form and held against all that is
/// known of the visit. It is one request to a model, now and then a second about one person's hands, and wakes nobody.
/// </summary>
/// <param name="turn">The turn that runs. It gets the photo, so the AI's questions are about that same one.</param>
/// <param name="photographer">What takes the photo.</param>
/// <param name="reader">What reads it.</param>
/// <param name="limits">How long a photo by itself may take, and how hard the reader may think.</param>
/// <param name="people">Numbers the people, and remembers them for the next photo.</param>
/// <param name="clock">The time, and the person's own time of day.</param>
/// <param name="isTold">
/// Whether the person was told of this photo and can still open it, so it stays; left out, that goes for none.
/// </param>
internal sealed class StoryLook(AwakeTurn turn, EyePhotographer photographer, PictureReader reader,
    WakeLimits limits, PeopleInThisChat people, TimeProvider clock, Func<EyePhoto, bool>? isTold = null)
{
    /// <summary>How a time is written for a model, which has to tell looks a few seconds apart.</summary>
    private const string ToTheSecond = "HH:mm:ss";

    /// <summary>As the reader's own effort says, and without one as the watch's does.</summary>
    private readonly LeastThinking _thinking = reader.Thinking ?? new LeastThinking(limits.Thinking);

    /// <summary>An action is asked about with no thinking, unless the reader has an effort of its own.</summary>
    private readonly LeastThinking _actionThinking = reader.Thinking ?? new LeastThinking(ReasoningEffort.None);

    private readonly LookSizes _sizes = new(limits.FullLookEvery, clock);

    private readonly VisitHands _hands = new(reader, limits.HandsEvery, clock);

    /// <summary>Where a person asked to keep the evidence of this test.</summary>
    public Action<WatchPhotoRead>? RecordTestRead { get; init; }

    /// <summary>What has the person finder look first and weighs what is read; none where there is no finder.</summary>
    public PhotoJudge? Judge { get; init; }

    /// <summary>What each photo goes through on its way to the reader.</summary>
    public PassedPhotos Passed { get; init => (field, Photos.WhenUnread) = (value, value.Unread.Add); } = new();

    /// <summary>Hears of the look's photo as soon as it is there; none while nobody wants it. It never waits.</summary>
    public Action<EyePhoto>? PhotoLanded { get; set; }

    /// <summary>Hears what each helper found in a photo, as soon as it did; none while nobody shows it.</summary>
    public Action<HelperFinding>? Found { get; init; }

    /// <summary>The visit of the newest look and when that was, set as one since the chat reads it meanwhile.</summary>
    private volatile Tuple<VisitRoom, DateTimeOffset>? _newest;

    private readonly UntoldLooks _untold = new();

    private VisitPicture _picture = new(clock.LocalTimeZone);

    /// <summary>All that is known of the visit.</summary>
    public VisitRoom Room { get; private set; } = new(people, limits.ForARoom(clock));

    /// <summary>The photos of the visit, those that no model read too.</summary>
    public VisitPhotos Photos { get; } = new(limits.PhotosKept, limits.PhotoBytes, isTold ?? (_ => false), clock);

    /// <summary>What has the Eye take them, beside all that goes on here.</summary>
    public PhotoPace Pace => field ??= new PhotoPace(photographer, Photos, limits, clock);

    /// <summary>
    /// The story as the newest look left it; none before the first. It stays that of the visit before until a new one
    /// has a look of its own, so the person can still ask about it.
    /// </summary>
    public ToldStory? Newest => _newest is not var (room, at)
        ? null : new ToldStory(at, ReferenceEquals(room, Room) ? TellStory() : room.TellStory(TellTime))
        { LastSeen = TellSeen(room), Shown = TellSeen(room, at) };

    /// <summary>Who was last seen in this visit, or who this look of it showed, to the second.</summary>
    private string TellSeen(VisitRoom room, DateTimeOffset? lookOf = null) =>
        room.TellLastSeen(when => LocalTimes.Write(when, clock, "HH:mm:ss"), lookOf);

    /// <summary>
    /// Whether the last look left something open that the next one may settle: somebody wasn't in it, a close-up made
    /// way for a warning, or it was at a smaller size and showed less than it might have.
    /// </summary>
    public bool WantsAnother => OwesALook || (reader.HasSmallerLooks && _sizes.IsInDoubt);

    /// <summary>Whether one more look is due even when no sensor notices anything.</summary>
    public bool OwesALook => Room.MissesSomebody || _hands.IsOwed;

    /// <summary>
    /// A new visit begins, of which nothing is known. Gives how many photos of the one before no model ever read.
    /// </summary>
    public int BeginVisit()
    {
        Pace.Burst?.Stop(PacketEnd.AnotherVisit);
        Room = new VisitRoom(people, limits.ForARoom(clock));
        _picture = new VisitPicture(clock.LocalTimeZone);
        _sizes.BeginVisit();
        Judge?.BeginVisit();
        _hands.BeginVisit();
        return Photos.BeginVisit();
    }

    /// <summary>The story of the visit so far, with the person's own times, and who else may be there.</summary>
    public string TellStory() => string.Join('\n',
        new[] { Room.TellStory(TellTime), Judge?.Maybes.TellStory() ?? "" }.Where(words => words.Length > 0));

    /// <summary>Asks the same guarded camera as the ordinary look, once, for a packet still.</summary>
    public async Task<EyePhoto?> TakePacketStillAsync(PhotoAttempt guard, CancellationToken stop)
    {
        var still = await photographer.TakeByItselfAsync(limits.Photo.UntilAsked, limits.Photo.Try, guard, stop,
            mayRetry: false);
        if (still is not null) Judge?.NoteStill(still, stop);
        return still;
    }

    /// <summary>Whether the model's settings say it sees pictures.</summary>
    public bool CanReadActions => reader.SeesPictures;

    /// <summary>The room for an answer about an action, with the time this reader needs to think.</summary>
    public DoingLimits WithTimeToThink(DoingLimits room) => reader.WithTimeToThink(room);

    /// <summary>The question with its pictures as small as this reader's settings want them.</summary>
    public DoingQuestion MakeSmaller(DoingQuestion question) => reader.MakeSmaller(question);

    /// <summary>Whether this question's pictures are small enough to be sent at all.</summary>
    public bool Allows(DoingQuestion question) => reader.Allows(question.ListPictures());

    /// <summary>
    /// Asks the same reader what the earlier photos show somebody doing, with the reader's own effort, and without one
    /// with no thinking or the least the model takes.
    /// </summary>
    public Task<DoingReading> ReadActionAsync(DoingQuestion question, DoingLimits room, CancellationToken stop) =>
        _actionThinking.ReadAsync(hard => reader.ReadDoingAsync(question with { Effort = hard }, room, stop));

    /// <summary>
    /// Takes the photo and reads it. It gives none when nothing was seen, and why is then in the turn. That the credit
    /// is used up goes on as a failure, since it is no fault of this one photo.
    /// </summary>
    /// <param name="thinksNow">Is told once, when the model turns out to take no request without thinking.</param>
    /// <param name="isQuiet">
    /// Whether every sensor notices nothing, asked once the photo is read. Somebody it misses has then gone.
    /// </param>
    /// <param name="stop">The stop of the turn.</param>
    public async Task<FollowedLook?> LookAsync(Action thinksNow, Func<bool> isQuiet, CancellationToken stop)
    {
        if (turn.TakeLook(asks: false, stop) is not TurnLook.First { Photo: var attempt }) return null;

        try
        {
            // The first word about a visit may have taken it already, and then this is that same photo.
            var photo = await attempt.TakeOnceAsync(() => Pace.TakeForALookAsync(attempt, stop));
            if (photo is not null)
            {
                Pace.NoteTaken(photo);
                // Before the paid read, which may take longer than what a detector sees in it stands.
                PhotoLanded?.Invoke(photo);
                var asked = await FirstInLine.RunAsync(() => ReadFirstAsync(photo, thinksNow, isQuiet, stop),
                    first => first.Hands);
                var look = Take(asked, isQuiet());
                look.NoteIn(turn, stop);
                return look;
            }

            turn.NoteTrouble(attempt.Hold is { } hold ? Troubles.NoLookFor(hold) : NoLook.EyeAway, null, stop);
        }
        catch (PhotoFailedException failure)
        {
            turn.NoteTrouble(Troubles.NoLookFor(failure.Why, attempt.WasAsked), failure.Said, stop);
        }
        catch (ReadingFailedException failure) when (failure.Why is not ReadingFailure.NoCredit)
        {
            _sizes.NoteFailed();
            turn.NoteRefused(failure, stop);
            turn.NoteTrouble(Troubles.NoReadingFor(failure.Why), null, stop);
        }

        return null;
    }

    /// <summary>A look came to nothing, which says how large the next photo goes out.</summary>
    public void NoteFailed() => _sizes.NoteFailed();

    /// <summary>
    /// Has the turn's photo read. When nobody is in it and the finder has somebody in a newer one meanwhile, that is
    /// read at once, still before all else that waits for the model. The visit knows by then that nobody was there.
    /// </summary>
    private async Task<AskedPhoto> ReadFirstAsync(EyePhoto photo, Action thinksNow, Func<bool> isQuiet,
        CancellationToken stop)
    {
        // Where the AI's words are waited for, nobody is told of before them.
        var tellsFirst = limits.WordsWithin <= TimeSpan.Zero;
        var asked = await ReadAsync(photo, thinksNow, stop, mayLetGo: true, tellsFirst);
        if (asked.Sooner is not { } sooner) return asked;

        Take(asked, isQuiet());
        Pace.NoteTaken(sooner);
        return await ReadAsync(sooner, thinksNow, stop, tellsFirst: tellsFirst);
    }

    /// <summary>The same look once the question about somebody's hands is answered, which the visit takes in.</summary>
    /// <param name="look">The look, as the person was told of it.</param>
    /// <param name="hands">Its <see cref="FollowedLook.Hands"/>.</param>
    /// <param name="stop">The stop of the turn.</param>
    public async Task<FollowedLook> TakeHandsAsync(FollowedLook look, Task<StoryReading> hands, CancellationToken stop)
    {
        var closer = Room.Hands.Take(look.InRoom, await hands.WaitAsync(stop));
        Passed.KeepScene(look.Seen.Seen!, () => DrawScene(look.Seen.Seen!, closer));
        return look with { InRoom = closer, Hands = null };
    }

    /// <summary>
    /// Has a model read a photo. It changes nothing of what is known, so it may run beside a turn, whose AI's questions
    /// stay about the turn's own photo.
    /// </summary>
    /// <param name="photo">The photo.</param>
    /// <param name="thinksNow">Is told once, when the model turns out to take no request without thinking.</param>
    /// <param name="stop">What ends it.</param>
    /// <param name="mayLetGo">Whether an empty photo may be let go for a newer one with somebody in it.</param>
    /// <param name="tellsFirst">
    /// Whether the person is told who came before the question about their hands is answered, and that is then taken in
    /// by <see cref="TakeHandsAsync"/>.
    /// </param>
    public async Task<AskedPhoto> ReadAsync(EyePhoto photo, Action thinksNow, CancellationToken stop,
        bool mayLetGo = false, bool tellsFirst = false)
    {
        var skipped = Photos.NoteReading(photo);
        var at = photo.TakenAt ?? clock.GetUtcNow();
        var finds = Judge is null ? null : await Judge.FindAsync(photo, stop);
        if (finds is not null)
            Hear(HelperName.PersonFinder, FindingWords.Tell(finds.Newest), FindingWords.SightOf(finds.Newest),
                FindingWords.CountPeople(finds.Newest));
        var (listed, others) = (people.List(), Room.ListOthers());
        // It passes once, and every question about it is asked with this same copy.
        var picture = new StoryPicture(Passed.Pass(photo, stop), TellTime(at));
        var question = new StoryQuestion([picture], listed, others, Room.TellStory(TellTime))
        {
            IsSmaller = _sizes.BeginLook()
        };
        if (finds is null)
        {
            var reading = await _thinking.ReadAsync(
                hard => reader.ReadStoryAsync(question with { Effort = hard }, StoryLimits.Default, stop), thinksNow);
            var read = new AskedPhoto(photo, at, listed, others, LookReader.Settle(reading, others), skipped);
            return await _hands.LookCloserAsync(read, this, _thinking, tellsFirst, stop);
        }

        var looks = new LookReader(reader, _thinking, Judge!) { MayLetGo = mayLetGo };
        var judged = await looks.ReadAsync(finds, question,
            (words, sees, count) => Hear(HelperName.LookingAgent, words, sees, count), RecordVerdict, thinksNow, stop);
        var weighed = new AskedPhoto(photo, at, listed, others, judged.Reading, skipped)
        {
            Verdict = judged.Judged.Verdict,
            Counted = judged.Counted,
            Sooner = judged.Sooner
        };
        // Whoever is sure stands in the finder's box by now, so a model that gives no places is asked about hands too.
        return await _hands.LookCloserAsync(weighed, this, _thinking, tellsFirst, stop);

        void Hear(HelperName who, string words, HelperSight sees, int? count)
        {
            var finding = new HelperFinding(who, words, sees, at) { People = count };
            // Quiet ends the turn, and from then on nobody is told anything of it.
            if (!stop.IsCancellationRequested) Found?.Invoke(finding);
        }

        void RecordVerdict(WatchVerdict verdict) => RecordTestRead?.Invoke(
            new WatchPhotoRead(photo, WatchPhotoStage.Story, null, null)
            { Verdict = verdict, Found = Judge?.ListFound(photo) });
    }

    /// <summary>Holds what a model read in a photo against all that is known of the visit.</summary>
    /// <param name="asked">The photo and the answer.</param>
    /// <param name="isQuiet">Whether every sensor notices nothing, so somebody it misses has gone.</param>
    public FollowedLook Take(AskedPhoto asked, bool isQuiet)
    {
        var (photo, at, listed, others, reading, _) = asked;
        if (Judge?.Visit.TakeNobodyBefore(at) is true) people.NoteNobody();
        // Its light is the photo's own, which no reader can tell.
        reading = reading with { IsLightUnsettled = photo.IsLightUnsettled };
        var look = Room.Take(reading, at, listed, others, isQuiet, asked.Counted);
        _sizes.NoteRead(reading, Room.MissesSomebody);
        _newest = Tuple.Create(Room, at);
        string[] names = [.. look.People.Select(person => person.TellName())];
        var marks = reading.Marks is { } places
            ? LabelledMarks.Of(places, names, [.. look.People.Select(person => person.TellPlate())])
            : null;
        Photos.NoteRead(photo, marks, look.People.Count > 0);
        Passed.KeepScene(photo, () => DrawScene(photo, look));
        if (RecordTestRead is { } record && !asked.IsOfAPacket)
        {
            record(StoryPhotoRead.Of(photo, marks, reading.WritingToYou ? reading.WithoutWords() : reading, names) with
            {
                Verdict = asked.Verdict,
                Found = Judge?.ListFound(photo)
            });
        }

        var seen = FollowedLook.See(photo, reading, look, marks) with { IsOfASet = asked.IsOfAPacket };
        return FollowedLook.Of(asked, look, seen, _untold.Take(look, seen));
    }

    /// <summary>The scene as it stands after this look, to be kept with its photo.</summary>
    private PhotoScene DrawScene(EyePhoto photo, RoomLook look) => KeptScene.Write(photo, look,
        Room.TakeScene(look.Untold, clock.GetUtcNow(), limits.Scene.Background).Scene, TellTime,
        scene => _picture.Draw(scene, look.At, Judge?.ListFound(photo)));

    private string TellTime(DateTimeOffset at) => LocalTimes.Write(at, clock, ToTheSecond);
}
