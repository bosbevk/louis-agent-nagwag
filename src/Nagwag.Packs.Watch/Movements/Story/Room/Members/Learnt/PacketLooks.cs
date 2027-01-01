using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Members.Learnt;

/// <summary>Gives what a packet says of somebody's hair, face and age to whoever of the visit that is.</summary>
internal static class PacketLooks
{
    /// <summary>The longest between the packet's newest photo and a look for both to show the same person.</summary>
    private static readonly TimeSpan MostApart = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Fills in what no look could tell of them. Only a place tells who it is, so it is left out where two are at it.
    /// </summary>
    /// <param name="members">Everybody of the visit.</param>
    /// <param name="looks">What the packet says.</param>
    /// <param name="at">When its newest photo was taken, in UTC.</param>
    public static void Fill(IReadOnlyList<RoomMember> members, IReadOnlyList<DoingLooks> looks, DateTimeOffset at)
    {
        foreach (var spot in new[] { StorySpot.Left, StorySpot.Middle, StorySpot.Right })
        {
            RoomMember[] there = [.. members.Where(one => one.IsSomebodyHere && one.Last.Spot == spot)];
            DoingLooks[] said = [.. looks.Where(one => one.Spot == spot)];
            if (there is [var who] && said is [var how] && (who.LastSeenAt - at).Duration() <= MostApart)
                who.Learn(how.Details);
        }
    }
}
