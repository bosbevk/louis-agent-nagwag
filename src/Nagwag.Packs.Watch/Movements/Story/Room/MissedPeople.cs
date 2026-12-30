using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.People;

namespace Nagwag.Packs.Watch.Movements.Story.Room;

/// <summary>The people of a visit who are here as far as is known, and weren't in the last clear picture.</summary>
/// <param name="members">Everybody and everything of the visit.</param>
internal sealed class MissedPeople(IReadOnlyList<RoomMember> members)
{
    /// <summary>How many there are.</summary>
    public int Count => members.Count(one => one is { Other: null, Presence: Presence.Here, Missed: > 0 });

    /// <summary>Takes in one look, and gives those who were missed often enough to have gone.</summary>
    /// <param name="seen">The people in it, as they were numbered.</param>
    /// <param name="here">The same, as the visit knows them.</param>
    /// <param name="isEverybody">Whether it clearly shows everybody. Any other misses nobody.</param>
    /// <param name="whenGone">How many clear looks in a row must miss somebody.</param>
    public IReadOnlyList<RoomMember> Take(IReadOnlyList<SeenPerson> seen, IReadOnlySet<RoomMember> here,
        bool isEverybody, int whenGone)
    {
        // Whoever may be the one without a number may still be here.
        var mayBe = seen.Where(person => person.Number is null).SelectMany(person => person.Stranger!.MayBe)
            .Select(person => (int?)person.First.Number).ToHashSet();
        List<RoomMember> missed =
        [
            .. members.Where(one => one is { Other: null, Presence: Presence.Here } && !here.Contains(one) &&
                                    !mayBe.Contains(one.Number))
        ];
        if (isEverybody) missed.ForEach(one => one.Miss());
        return [.. missed.Where(one => one.Missed >= whenGone)];
    }
}
