using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Beside;

/// <summary>
/// Knows that everybody went as soon as the person finder has two newer photos of nobody, so that waits for no model.
/// </summary>
/// <param name="parts">What the waking works with.</param>
/// <param name="seen">What has the visit go by it.</param>
internal sealed class WhoWent(AwakeParts parts, SeenNow seen)
{
    /// <summary>The photo by which they went, and how many they were; none before that.</summary>
    private (EyePhoto Photo, int People)? _went;

    /// <summary>
    /// Whether the person finder had whoever the last look showed, and newer photos clearly have nobody for about a
    /// second. Somebody whom only a model sees never goes by this.
    /// </summary>
    public static bool IsSeen(StoryLook story, FollowedLook? last) => FindPhoto(story, last) is not null;

    /// <summary>The last look once more, with nobody in it any more; none while that isn't seen.</summary>
    public FollowedLook? Take(TurnBeside turn, FollowedLook? last)
    {
        var story = turn.Story;
        if (last is null || FindPhoto(story, last) is not { TakenAt: { } at } photo) return null;

        var before = last.InRoom.Reading;
        _went = (photo, Math.Max(1, before.MostPeople));
        var nobody = before with
        {
            Count = 0,
            Persons = [],
            Marks = null,
            Opinion = SecondOpinion.None
        };
        var asked = new AskedPhoto(photo, at, parts.People.List(), story.Room.ListOthers(), nobody, Skipped: 0)
        {
            Verdict = new WatchVerdict(SpotterSaid.None, ModelSaid.CannotTell, PersonVerdict.Nobody, 0,
                SecondOpinion.None, 0),
            Counted = CountedPeople.Nobody,
            IsOfAPacket = true
        };
        // Two photos bear it out, as a quiet moment does.
        var look = story.Take(asked, isQuiet: true);
        parts.Log.WriteLook(turn.MovementAt, look);
        seen.Note(look);
        return look;
    }

    /// <summary>
    /// Whether this answer is only about them from before they went, or they would come back by it. One with a warning
    /// that is news, or with more people, counts all the same.
    /// </summary>
    public bool IsOnlyOfThem(StoryLook story, AskedPhoto asked) =>
        _went is var (photo, people) && asked.Photo.CaptureSequence < photo.CaptureSequence &&
        asked.Reading.MostPeople <= people && !story.Room.Hands.HasNewWarning(asked.Reading, asked.At);

    private static EyePhoto? FindPhoto(StoryLook story, FollowedLook? last)
    {
        // Writing in the picture may have given a model its words.
        if (last is not { InRoom: { Reading.WritingToYou: false } room, Seen.Seen: { } photo }) return null;
        if (room.Reading.Persons.Count == 0 && !room.MissesSomebody) return null;
        if (room.Reading.Persons.Any(person => !person.IsInABox)) return null;

        return story.Judge?.FindEmptied() is { } nobody && nobody.CaptureSequence > photo.CaptureSequence &&
               nobody.TakenAt > room.At
            ? nobody
            : null;
    }
}
