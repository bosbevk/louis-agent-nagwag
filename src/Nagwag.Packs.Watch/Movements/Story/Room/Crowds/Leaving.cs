using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Crowds;

/// <summary>
/// Notes who and what isn't there any more. Once several people came, nobody is told that an animal of long before
/// them is gone.
/// </summary>
/// <param name="members">Everybody and everything of the visit.</param>
/// <param name="untold">Where it goes.</param>
/// <param name="crowd">The crowd of the visit.</param>
internal sealed class Leaving(IReadOnlyList<RoomMember> members, UntoldSteps untold, Crowd crowd)
{
    /// <summary>How long before the people an animal came that has nothing to do with them.</summary>
    private static readonly TimeSpan LongBefore = TimeSpan.FromSeconds(15);

    /// <summary>When the first came of several who left together; none before any did.</summary>
    private DateTimeOffset? _severalSince;

    /// <summary>These of the ones who are there aren't any more.</summary>
    public void Take(DateTimeOffset at, Predicate<RoomMember> isGone)
    {
        List<RoomMember> gone = [.. members.Where(one => one.Presence is Presence.Here && isGone(one))];
        foreach (var member in gone)
        {
            var kind = member.Leave();
            if (member.IsMaybe) continue;

            var mustBeTold = OthersNews.MustBeTold(member, kind);
            untold.Note(member, at, kind, "", mustBeTold, isAside: IsOfLongBefore(member));
        }

        List<RoomMember> people = [.. gone.Where(one => one.Other is null)];
        if (people.Count > 1 && !members.Any(one => one.IsSomebodyHere))
            _severalSince = people.Min(one => one.HereSince);
    }

    private bool IsOfLongBefore(RoomMember member) => member.Other is { IsAnimal: true } &&
        (crowd.Since ?? _severalSince) is { } came && came - member.HereSince >= LongBefore;
}
