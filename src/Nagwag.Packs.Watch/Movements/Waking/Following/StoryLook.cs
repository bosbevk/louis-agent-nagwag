using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Messages.Open;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Story.Open;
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
/// <param name="photos">How long a photo by itself may take.</param>
/// <param name="people">Numbers the people, and remembers them for the next photo.</param>
/// <param name="clock">The time, and the person's own time of day.</param>
/// <param name="effort">How hard the reader may think.</param>
/// <param name="openTakenOverWithin">
/// How long after the last look a new visit takes over what is open; left out, as long as the limits say by default.
/// </param>
internal sealed class StoryLook(AwakeTurn turn, EyePhotographer photographer, PictureReader reader,
    EventPhotoLimits photos, PeopleInThisChat people, TimeProvider clock,
    ReasoningEffort effort = ReasoningEffort.None, TimeSpan? openTakenOverWithin = null)
{
    /// <summary>How a time is written for a model, which has to tell looks a few seconds apart.</summary>
    private const string ToTheSecond = "HH:mm:ss";

    private readonly LeastThinking _thinking = new(effort);

    /// <summary>The visit of the newest look and when that was, set as one since the chat reads it meanwhile.</summary>
    private volatile Tuple<VisitRoom, DateTimeOffset>? _newest;

    /// <summary>All that is known of the visit.</summary>
    public VisitRoom Room { get; private set; } = new(people, RoomLimits.Default);

    /// <summary>What stays open whatever the next photo shows, also into a visit that follows soon.</summary>
    public OpenThings Open { get; } = new(clock, openTakenOverWithin ?? WakeLimits.Default.OpenTakenOverWithin);

    /// <summary>
    /// The story as the newest look left it; none before the first. It stays that of the visit before until a new one
    /// has a look of its own, so the person can still ask about it.
    /// </summary>
    public ToldStory? Newest => _newest is var (room, at) ? new ToldStory(at, TellOf(room)) : null;

    /// <summary>A new visit begins, of which nothing is known but what is still open.</summary>
    public void BeginVisit()
    {
        Room = new VisitRoom(people, RoomLimits.Default);
        Open.BeginVisit();
    }

    /// <summary>The story of the visit so far, with the person's own times.</summary>
    public string TellStory() => TellOf(Room);

    /// <summary>
    /// The person was told of these steps of a look, in these words. Those of what is open are kept apart from the
    /// room's, so it is told to both.
    /// </summary>
    public void NoteTold(RoomLook look, IReadOnlyList<RoomStep> steps, string said)
    {
        Room.NoteTold(look with { Untold = steps }, said, clock.GetUtcNow());
        Open.NoteTold(steps);
    }

    /// <summary>
    /// An answer about the look's photo may name a thing on the safety list. Gives the look with what is news by that.
    /// </summary>
    public FollowedLook TakeAnswered(FollowedLook look, IReadOnlyList<WatchedThing> things)
    {
        if (things.Count == 0) return look;

        var room = look.InRoom;
        Open.TakeAnswered(things, room.Reading, room.People, room.At);
        return look with { InRoom = room with { Untold = [.. room.Untold.Union(Open.Untold)] } };
    }

    /// <summary>
    /// Takes the photo and reads it. It gives none when nothing was seen, and why is then in the turn. That the credit
    /// is used up goes on as a failure, since it is no fault of this one photo.
    /// </summary>
    /// <param name="thinksNow">Is told once, when the model turns out to take no request without thinking.</param>
    /// <param name="stop">The stop of the turn.</param>
    public async Task<FollowedLook?> LookAsync(Action thinksNow, CancellationToken stop)
    {
        if (turn.TakeLook(asks: false, stop) is not TurnLook.First { Photo: var attempt }) return null;

        try
        {
            // The first word about a visit may have taken it already, and then this is that same photo.
            var photo = await attempt.TakeOnceAsync(
                () => photographer.TakeByItselfAsync(photos.UntilAsked, photos.Try, attempt, stop));
            if (photo is not null) return await ReadAsync(photo, thinksNow, stop);

            turn.NoteTrouble(attempt.Hold is { } hold ? Troubles.NoLookFor(hold) : NoLook.EyeAway, null, stop);
        }
        catch (PhotoFailedException failure)
        {
            turn.NoteTrouble(Troubles.NoLookFor(failure.Why, attempt.WasAsked), failure.Said, stop);
        }
        catch (ReadingFailedException failure) when (failure.Why is not ReadingFailure.NoCredit)
        {
            turn.NoteRefused(failure.Fault, stop);
            turn.NoteTrouble(Troubles.NoReadingFor(failure.Why), null, stop);
        }

        return null;
    }

    /// <summary>Has the photo read, and holds what it shows against the visit.</summary>
    private async Task<FollowedLook> ReadAsync(EyePhoto photo, Action thinksNow, CancellationToken stop)
    {
        var at = photo.TakenAt ?? clock.GetUtcNow();
        var (listed, others) = (people.List(), Room.ListOthers());
        var picture = new StoryPicture(photo.ToPictureToRead(), TellTime(at));
        var question = new StoryQuestion([picture], listed, others, TellStory());
        var reading = await _thinking.ReadAsync(
            hard => reader.ReadStoryAsync(question with { Effort = hard }, StoryLimits.Default, stop), thinksNow);
        // One that was left behind may come after the next look, or in another visit.
        stop.ThrowIfCancellationRequested();

        var look = Room.Take(reading, at, listed, others);
        Open.Take(reading, look.People, at);
        look = look with { Untold = [.. look.Untold, .. Open.Untold] };
        _newest = Tuple.Create(Room, at);
        var marks = reading.Marks is { } places
            ? LabelledMarks.Of(places, [.. look.People.Select(person => person.TellName())])
            : null;
        var seen = new TurnEnd(Seen: photo, Reading: reading.ToLook().Reading, Names: look.People) { Marks = marks };
        turn.NoteNames(look.People, stop);
        turn.NoteMarks(marks, stop);
        turn.NoteSeen(photo, seen.Reading!, stop);
        return new FollowedLook(look, seen);
    }

    /// <summary>This room's story, after what is open. No limit of the story counts that, so it stays.</summary>
    private string TellOf(VisitRoom room)
    {
        var (open, story) = (Open.TellInTheStory(), room.TellStory(TellTime));
        return open.Length == 0 || story.Length == 0 ? $"{open}{story}" : $"{open}\n{story}";
    }

    private string TellTime(DateTimeOffset at) => LocalTimes.Write(at, clock, ToTheSecond);
}
