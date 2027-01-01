using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Room;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Maybe.Late;

/// <summary>The one place for what the person reads of somebody who was found late in an older photo.</summary>
internal static class LateWords
{
    /// <summary>
    /// When that photo was taken and where in it they are. Of more new people it tells of the one the finder is surest
    /// of, and never of somebody the person knows of.
    /// </summary>
    public static string Tell(LatePerson late, TimeProvider clock)
    {
        // Without the Eye's own time, the one at which the photo came in is the nearest there is.
        var at = late.Photo.TakenAt ??
                 clock.GetUtcNow() - clock.GetElapsedTime(late.Photo.CameAt ?? clock.GetTimestamp());
        var surest = late.New.MaxBy(one => one.Score)!;
        var spot = StateWords.TellSpot(Sighting.SpotOf(surest.Area));
        var found = new AtHoles(LocalTimes.Write(at, clock, "HH:mm:ss"), spot);
        return MessageText.Format(RoomMessage.FoundLate, found);
    }
}
