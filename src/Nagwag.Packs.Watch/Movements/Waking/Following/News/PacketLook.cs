using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.News;

/// <summary>
/// Makes a look of what a packet saw: the last look once more, with what the one person in it does by now. So it goes
/// the same way as any other look, and the visit alone says what of it is new.
/// </summary>
internal static class PacketLook
{
    /// <summary>
    /// The look; none when the visit knows something newer, or when it isn't sure that both are about the same one
    /// person.
    /// </summary>
    /// <param name="last">The last look the visit took in.</param>
    /// <param name="news">What the packet saw.</param>
    /// <param name="people">The people who are known in this chat.</param>
    /// <param name="others">The animals and things of the visit.</param>
    public static AskedPhoto? Make(FollowedLook last, PacketNews news, IReadOnlyList<ListedPerson> people,
        IReadOnlyList<ListedOther> others)
    {
        var (room, reading) = (last.InRoom, last.InRoom.Reading);
        // Writing in the picture may have given a model its words, and a packet's answer doesn't say so.
        if (news.At <= room.At || room.MissesSomebody || reading.WritingToYou) return null;
        if (reading.Persons is not [var person] || room.People is not [{ Number: { } number }]) return null;
        if (people.All(one => one.Number != number)) return null;

        var now = person with
        {
            Seen = person.Seen with { Like = number, IsSomebodyElse = false },
            Does = news.Does
        };
        if (news.Area is { } area)
            now = now with { Area = area, Spot = Sighting.SpotOf(area), IsInABox = true, HasOwnBox = true };
        // The boxes of the last photo aren't this one's.
        var look = reading with { Count = 1, Persons = [now], Marks = null };
        return new AskedPhoto(news.Photo, news.At, people, others, look, Skipped: 0)
        {
            Verdict = news.Verdict,
            Counted = news.Verdict is null ? null : new CountedPeople(1, 1, []),
            IsOfAPacket = true
        };
    }
}
