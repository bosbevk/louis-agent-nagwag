using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Reading.Story;

namespace Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;

/// <summary>
/// What was warned of in a visit, and of whom, so the same isn't told over and over. In doubt whether somebody is
/// another one it waits a few minutes, and two who are there together are never taken for one.
/// </summary>
internal sealed class ToldWarnings
{
    /// <summary>How long a warning waits that may be of the one it was told of before.</summary>
    private static readonly TimeSpan SameAgainAfter = TimeSpan.FromMinutes(5);

    /// <summary>The same for what may be a break-in, where a second one must not wait that long.</summary>
    private static readonly TimeSpan SameBreakInAgainAfter = TimeSpan.FromMinutes(1);

    private readonly List<Told> _told = [];

    /// <summary>
    /// The warnings of a look that have to be told now, each of which is that once. With writing in the picture they
    /// come without the model's words, since the writing may have given it those.
    /// </summary>
    /// <param name="reading">All that was read in the look.</param>
    /// <param name="at">When it was, in UTC.</param>
    /// <param name="seen">Who each person in it is, in the same order.</param>
    /// <param name="list">What is warned of.</param>
    public List<(RoomMember Who, Warning Warning)> TakeNew(StoryReading reading, DateTimeOffset at,
        IReadOnlyList<RoomMember> seen, AtOnceList list)
    {
        List<(RoomMember, Warning)> news = [];
        var here = seen.ToHashSet();
        foreach (var (person, who) in reading.Persons.Zip(seen))
            foreach (var warning in Warnings.Find(Sighting.SightingOf(person).WithSureFace(who.CoveredInARow),
                who.HereSince, at, list))
            {
                if (warning.Named.All(name => Find(warning.Kind, name).Any(one => IsKnown(one, who, at, here))))
                    continue;

                _told.AddRange(warning.Named.Select(name => new Told(who, warning.Kind, name, at)));
                news.Add((who, reading.WritingToYou ? warning.WithoutWords() : warning));
            }

        return news;
    }

    /// <summary>
    /// Whether a reading the visit didn't take in yet has a warning that is news. Somebody it can't name stands for
    /// one who was warned of and isn't in it.
    /// </summary>
    /// <param name="reading">The reading.</param>
    /// <param name="at">When its photo was taken, in UTC.</param>
    /// <param name="members">All who are known in the visit.</param>
    /// <param name="list">What is warned of.</param>
    public bool HasNew(StoryReading reading, DateTimeOffset at, IReadOnlyList<RoomMember> members, AtOnceList list)
    {
        RoomMember?[] named =
        [
            .. reading.Persons.Select(person => members.FirstOrDefault(member =>
                member is { Other: null, Number: { } number } && number == person.Seen.Like))
        ];
        var here = named.OfType<RoomMember>().ToHashSet();
        return reading.Persons.Zip(named).Any(one => Warnings
            .Find(Sighting.SightingOf(one.First).WithSureFace((one.Second?.CoveredInARow ?? 0) + 1),
                one.Second?.HereSince ?? at, at, list)
            .Any(warning => IsNew(one.Second, warning, at, here)));
    }

    /// <summary>What was told of one who couldn't be placed was of this one, whom they turned out to be.</summary>
    public void Move(RoomMember from, RoomMember to)
    {
        foreach (var (at, one) in _told.Index().Where(one => one.Item.Who == from).ToList())
            _told[at] = one with { Who = to };
    }

    /// <summary>Forgets what was told of anybody else than these.</summary>
    public void KeepOnly(IReadOnlyCollection<RoomMember> members) => _told.RemoveAll(one => !members.Contains(one.Who));

    /// <summary>Whether this is news of them, who from then on count as there.</summary>
    private bool IsNew(RoomMember? who, Warning warning, DateTimeOffset at, HashSet<RoomMember> here)
    {
        List<RoomMember> same = [];
        foreach (var name in warning.Named)
        {
            var known = Find(warning.Kind, name).FirstOrDefault(one => IsKnown(one, who, at, here) ||
                (who is null && one.Who.Presence is Presence.Here && !here.Contains(one.Who)));
            if (known is null) return true;

            same.Add(known.Who);
        }

        if (who is null) here.UnionWith(same);
        return false;
    }

    private IEnumerable<Told> Find(StepKind kind, string name) =>
        _told.Where(one => one.Kind == kind && one.Name == name);

    /// <summary>
    /// Whether this was told of them, or may have been a moment ago. It wasn't once somebody it was told of stands
    /// beside them.
    /// </summary>
    private bool IsKnown(Told told, RoomMember? who, DateTimeOffset at, IReadOnlySet<RoomMember> here) =>
        told.Who == who || (at - told.At < WaitFor(told.Kind) &&
                            !Find(told.Kind, told.Name).Any(one => here.Contains(one.Who)));

    private static TimeSpan WaitFor(StepKind kind) =>
        kind is StepKind.HasAWeapon or StepKind.TriesToGetIn or StepKind.Climbs
            ? SameBreakInAgainAfter
            : SameAgainAfter;

    /// <summary>One thing that was told of somebody, and when.</summary>
    private sealed record Told(RoomMember Who, StepKind Kind, string Name, DateTimeOffset At);
}
