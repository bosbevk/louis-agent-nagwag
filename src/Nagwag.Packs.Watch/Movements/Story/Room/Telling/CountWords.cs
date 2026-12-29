using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Room;
using Nagwag.Packs.Watch.Messages.Room.Holes;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling;

/// <summary>How many people a look counted, in words.</summary>
internal static class CountWords
{
    /// <summary>So many people; none for a look that couldn't tell.</summary>
    public static string Tell(int? count)
    {
        if (count is not { } people) return MessageText.Format(RoomMessage.UnknownPeople);
        if (people == 0) return MessageText.Format(RoomMessage.Nobody);
        if (people == 1) return MessageText.Format(RoomMessage.OnePerson);

        var some = new PeopleCountHoles(people);
        return MessageText.Format(RoomMessage.SomePeople, some);
    }
}
