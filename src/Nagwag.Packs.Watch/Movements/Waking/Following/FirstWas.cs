using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Crowds;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Reading.First;

namespace Nagwag.Packs.Watch.Movements.Waking.Following;

/// <summary>
/// Which steps of a look the first word about the same photo told already, so one person who comes is told of once.
/// </summary>
internal static class FirstWas
{
    /// <summary>
    /// The people who came, when a sure first word had at least as many of them, and the one it named by the same word.
    /// None when anything of that differs, since the look then says something that the person didn't read.
    /// </summary>
    public static IReadOnlyList<RoomStep> FindTold(FollowedLook look, AwakeTurn turn)
    {
        if (turn.FirstTold is not { Sure: true } first) return [];

        // A crowd is told again only once it has grown, and the first word gave its number.
        if (look.InRoom.Untold.FirstOrDefault(step => step.Kind is StepKind.Crowd) is { People: { } people } crowd)
            return people < first.Count + Crowd.GrowsBy ? [crowd] : [];

        List<RoomStep> came =
        [
            .. look.InRoom.Untold.Where(step => step is { Kind: StepKind.Came, IsOfAPerson: true } &&
                                                step.At == look.InRoom.At)
        ];
        var isTheSame = came.Count <= first.Count && !came.Exists(step => step.IsUnsure) &&
                        (first.Count > 1 || first.Who is FirstWho.Person ||
                         came.TrueForAll(step => step.Who.StartsWith(first.Who.Wire(), StringComparison.Ordinal)));
        return isTheSame ? came : [];
    }
}
