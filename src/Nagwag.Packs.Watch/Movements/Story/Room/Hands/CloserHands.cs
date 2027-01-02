using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.Story;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Hands;

/// <summary>
/// What a close-up of somebody's hands adds to a look whose line the person may have read already. It warns as the look
/// itself would, and else says nothing that goes against that line.
/// </summary>
/// <param name="gate">What the visit holds while it changes.</param>
/// <param name="members">Who and what is in the visit.</param>
/// <param name="untold">What the person wasn't told of.</param>
/// <param name="warned">What was warned of.</param>
/// <param name="list">What is warned of at once.</param>
internal sealed class CloserHands(Lock gate, IReadOnlyList<RoomMember> members, UntoldSteps untold,
    ToldWarnings warned, AtOnceList list)
{
    /// <summary>Whether this reading, which the visit didn't take in yet, has a warning that is news.</summary>
    public bool HasNewWarning(StoryReading reading, DateTimeOffset at)
    {
        lock (gate) return warned.HasNew(reading, at, members, list);
    }

    /// <summary>The look with what the close-up adds to it, which the person still has to hear of.</summary>
    /// <param name="look">The look, as the visit took it in.</param>
    /// <param name="closer">Its reading with the close-up's answer in it.</param>
    public RoomLook Take(RoomLook look, StoryReading closer)
    {
        lock (gate)
        {
            List<RoomMember> here = [.. look.People.Select(Find).OfType<RoomMember>()];
            // Whose hands these are is known by their place in the list alone.
            if (here.Count != look.People.Count || here.Count != closer.Persons.Count) return look;

            var before = untold.List();
            var warnings = warned.TakeNew(closer, look.At, here, list).ToLookup(one => one.Who, one => one.Warning);
            foreach (var (member, person) in here.Zip(closer.Persons))
            {
                var now = Sighting.SightingOf(person, look.Reading.IsLightUnsettled);
                Note(member, now, look.At, [.. warnings[member]]);
            }

            return look with
            {
                Reading = look.Reading with { Persons = closer.Persons },
                Untold = [.. look.Untold, .. untold.List().Except(before)]
            };
        }
    }

    private void Note(RoomMember member, Sighting now, DateTimeOffset at, IReadOnlyList<Warning> warnings)
    {
        var held = member.Last.Holds ?? "";
        // The person may have read that they hold something else, and only a warning is worth saying otherwise.
        if (warnings.Count == 0 && now.Holds?.Contains(held, StringComparison.OrdinalIgnoreCase) is not true) return;

        member.Hold(now);
        foreach (var warning in warnings) untold.Note(member, at, warning.Kind, warning.Words, mustBeTold: true);
        if (warnings.Count == 0 && held.Length == 0 && now.Holds is { Length: > 0 } thing)
            untold.Note(member, at, StepKind.PickedUp, thing, mustBeTold: false);
    }

    private RoomMember? Find(SeenPerson person) => members.FirstOrDefault(one => one.Other is null &&
        (person.Number is { } number ? one.Number == number : one.Number is null && one.Stranger == person.Stranger));
}
