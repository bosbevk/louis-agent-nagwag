using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;

namespace Nagwag.Packs.Watch.Movements.Waking.Following;

/// <summary>
/// A look the program begins by itself: the turn's one photo, read in the short form and held against all that is
/// known of the visit. It is one request to a model, and wakes nobody.
/// </summary>
/// <param name="turn">The turn that runs. It gets the photo, so the AI's questions are about that same one.</param>
/// <param name="photographer">What takes the photo.</param>
/// <param name="reader">What reads it.</param>
/// <param name="limits">How long a photo by itself may take, and how hard the reader may think.</param>
/// <param name="people">Numbers the people, and remembers them for the next photo.</param>
/// <param name="clock">The time, and the person's own time of day.</param>
internal sealed class StoryLook(AwakeTurn turn, EyePhotographer photographer, PictureReader reader,
    WakeLimits limits, PeopleInThisChat people, TimeProvider clock)
{
    /// <summary>How a time is written for a model, which has to tell looks a few seconds apart.</summary>
    private const string ToTheSecond = "HH:mm:ss";

    private readonly LeastThinking _thinking = new(limits.Thinking);
    private readonly LookSizes _sizes = new(limits.FullLookEvery, clock);

    /// <summary>The visit of the newest look and when that was, set as one since the chat reads it meanwhile.</summary>
    private volatile Tuple<VisitRoom, DateTimeOffset>? _newest;

    /// <summary>All that is known of the visit.</summary>
    public VisitRoom Room { get; private set; } = new(people, RoomFor(limits));

    /// <summary>
    /// The story as the newest look left it; none before the first. It stays that of the visit before until a new one
    /// has a look of its own, so the person can still ask about it.
    /// </summary>
    public ToldStory? Newest => _newest is var (room, at) ? new ToldStory(at, room.TellStory(TellTime)) : null;

    /// <summary>
    /// Whether the last look left something open that the next one may settle: somebody wasn't in it, or it was at a
    /// smaller size and showed less than it might have.
    /// </summary>
    public bool WantsAnother => Room.MissesSomebody || (reader.HasSmallerLooks && _sizes.IsInDoubt);

    /// <summary>A new visit begins, of which nothing is known.</summary>
    public void BeginVisit()
    {
        Room = new VisitRoom(people, RoomFor(limits));
        _sizes.BeginVisit();
    }

    /// <summary>The story of the visit so far, with the person's own times.</summary>
    public string TellStory() => Room.TellStory(TellTime);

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
            var photo = await attempt.TakeOnceAsync(
                () => photographer.TakeByItselfAsync(limits.Photo.UntilAsked, limits.Photo.Try, attempt, stop));
            if (photo is not null) return await ReadAsync(photo, thinksNow, isQuiet, stop);

            turn.NoteTrouble(attempt.Hold is { } hold ? Troubles.NoLookFor(hold) : NoLook.EyeAway, null, stop);
        }
        catch (PhotoFailedException failure)
        {
            turn.NoteTrouble(Troubles.NoLookFor(failure.Why, attempt.WasAsked), failure.Said, stop);
        }
        catch (ReadingFailedException failure) when (failure.Why is not ReadingFailure.NoCredit)
        {
            _sizes.NoteFailed();
            turn.NoteRefused(failure.Fault, stop);
            turn.NoteTrouble(Troubles.NoReadingFor(failure.Why), null, stop);
        }

        return null;
    }

    /// <summary>Has the photo read, and holds what it shows against the visit.</summary>
    private async Task<FollowedLook> ReadAsync(EyePhoto photo, Action thinksNow, Func<bool> isQuiet,
        CancellationToken stop)
    {
        var at = photo.TakenAt ?? clock.GetUtcNow();
        var (listed, others) = (people.List(), Room.ListOthers());
        var picture = new StoryPicture(photo.ToPictureToRead(), TellTime(at));
        var question = new StoryQuestion([picture], listed, others, TellStory())
        {
            IsSmaller = _sizes.BeginLook()
        };
        var reading = await _thinking.ReadAsync(
            hard => reader.ReadStoryAsync(question with { Effort = hard }, StoryLimits.Default, stop), thinksNow);
        // One that was left behind may come after the next look, or in another visit.
        stop.ThrowIfCancellationRequested();

        var look = Room.Take(reading, at, listed, others, isQuiet());
        _sizes.NoteRead(reading, Room.MissesSomebody);
        _newest = Tuple.Create(Room, at);
        var marks = reading.Marks is { } places
            ? LabelledMarks.Of(places, [.. look.People.Select(person => person.TellName())],
                [.. look.People.Select(person => person.TellPlate())])
            : null;
        var seen = new TurnEnd(Seen: photo, Reading: reading.ToLook().Reading, Names: look.People) { Marks = marks };
        turn.NoteNames(look.People, stop);
        turn.NoteMarks(marks, stop);
        turn.NoteSeen(photo, seen.Reading!, stop);
        return new FollowedLook(look, seen);
    }

    /// <summary>How much of a visit is remembered, with what a person set for a step made again.</summary>
    private static RoomLimits RoomFor(WakeLimits limits) =>
        RoomLimits.Default with { SameStepAgainAfter = limits.SameStepAgainAfter };

    private string TellTime(DateTimeOffset at) => LocalTimes.Write(at, clock, ToTheSecond);
}
