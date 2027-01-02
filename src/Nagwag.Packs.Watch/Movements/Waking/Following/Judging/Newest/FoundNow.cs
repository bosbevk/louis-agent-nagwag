using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Waking.Told.Seen;
using Nagwag.Packs.Watch.Spotting.Stills;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Newest;

/// <summary>Who is in the newest photos that the person finder looked at, which a model may read much later.</summary>
internal static class FoundNow
{
    /// <summary>That of this visit; none where there is no finder or it looked at nothing yet.</summary>
    /// <param name="story">The visit.</param>
    /// <param name="tellTime">Writes a time as the person reads times.</param>
    public static FoundLately? In(StoryLook? story, Func<DateTimeOffset, string> tellTime)
    {
        if (story?.Judge is not { } judge || judge.ListLooked() is not [.., var newest] looked) return null;

        var last = looked.ToList().FindLastIndex(one => ListPeople(one.Finds).Count > 0);
        if (last < 0) return new FoundLately(newest.At, "");

        var (at, finds) = looked[last];
        var shown = story.Room.Ways.TellShown(ListPeople(finds), judge.FindWays(), at, tellTime);
        return last == looked.Count - 1
            ? new FoundLately(at, shown)
            : new FoundLately(newest.At, "") { LastAt = at, Last = shown, IsGone = looked.Count - last > 2 };

        // Whoever was looked at closely and is nobody, such as a statue, is there all the time.
        List<FoundPerson> ListPeople(StillFinds one) =>
            [.. FoundPerson.ListIn(one).Where(person => !judge.Maybes.IsMuted(person))];
    }
}
