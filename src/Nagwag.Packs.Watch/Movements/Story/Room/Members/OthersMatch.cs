using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.People.Knowing;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Members;

/// <summary>
/// Which animal or thing of before each one in a look is, as <see cref="PhotoMatch"/> says it of people: all of them at
/// once, and an animal stays the one it was in a doubt. People aren't matched here: they are known by their looks.
/// </summary>
/// <param name="known">The animals and things of the visit.</param>
/// <param name="sent">The numbers of those the reader could name.</param>
internal sealed class OthersMatch(IReadOnlyList<RoomMember> known, IReadOnlySet<int> sent)
{
    /// <summary>
    /// The animals and things among these, as a reader is given them to tell them by. A maybe stays out: a reader that
    /// took a gate for a car would only hear its own words back.
    /// </summary>
    public static IReadOnlyList<ListedOther> List(IEnumerable<RoomMember> members) =>
    [
        .. from member in members
           let other = member.Other
           where other is not null && !member.IsMaybe
           let number = member.Number.GetValueOrDefault()
           orderby number
           select new ListedOther(number, other.Kind, member.Name.What, other.Colour, other.Size)
    ];

    /// <summary>
    /// The one of before that each of these is, in their order; none for a new one. It is unsure when it was read
    /// as something else, or when it had gone and the reader didn't name it.
    /// </summary>
    public IReadOnlyList<(RoomMember? Known, bool IsUnsure)> Match(IReadOnlyList<StoryOther> seen)
    {
        var kept = new RoomMember?[seen.Count];
        var pairs = from at in Enumerable.Range(0, seen.Count)
                    from before in known
                    where MayBe(seen[at], before)
                    orderby IsNamed(seen[at], before) descending, before.Presence is Presence.Here descending,
                        CountCloseness(seen[at], before) descending
                    select (at, before);
        foreach (var (at, before) in pairs.ToList())
        {
            if (kept[at] is null && !kept.Contains(before)) kept[at] = before;
        }

        return [.. kept.Select((before, at) => (before, before is not null && IsUnsure(seen[at], before)))];
    }

    private bool IsNamed(StoryOther now, RoomMember before) =>
        now.Like == before.Number && WasSent(before);

    private bool WasSent(RoomMember before) => before.Number is { } number && sent.Contains(number);

    /// <summary>Whether nothing speaks against it that this is the one of before.</summary>
    private bool MayBe(StoryOther now, RoomMember before)
    {
        var then = before.Other!;
        if (now.IsAnotherOne && WasSent(before)) return false;
        if (now.IsAnimal != then.IsAnimal) return false;

        var (isOtherKind, isOtherColour) = (AreTwoKinds(now, then), AreTwoColours(now, then));
        return now switch
        {
            // One look may read the kind or the colour wrong, and hardly both. Whoever comes back must fit in both.
            { IsAnimal: true } when before.Presence is Presence.Here => !(isOtherKind && isOtherColour),
            { IsAnimal: true } => !isOtherKind && !isOtherColour,
            { Kind: OtherKind.Vehicle } => then.Kind is OtherKind.Vehicle && !isOtherColour,
            _ => then.Kind is OtherKind.Thing && AreCalledAlike(now, then)
        };
    }

    private bool IsUnsure(StoryOther now, RoomMember before) =>
        AreTwoKinds(now, before.Other!) || AreTwoColours(now, before.Other!) ||
        (before.Presence is not Presence.Here && !IsNamed(now, before));

    /// <summary>How well this fits the one of before. What it is counts most, and then where it was.</summary>
    private static double CountCloseness(StoryOther now, RoomMember before)
    {
        var then = before.Other!;
        double closeness = 0;
        if (now.Kind == then.Kind) closeness += 2;
        if (AreCalledAlike(now, then)) closeness++;
        if (now.Colour == then.Colour) closeness++;
        if (now.Size == then.Size) closeness++;
        if (now.Area is { } area && before.Last.Area is { } last) closeness += Overlap.CountShare(area, last);
        return closeness;
    }

    /// <summary>Whether both were made out, and as two kinds.</summary>
    private static bool AreTwoKinds(StoryOther one, StoryOther other) =>
        one.Kind != other.Kind && one.Kind is not OtherKind.OtherAnimal && other.Kind is not OtherKind.OtherAnimal;

    private static bool AreTwoColours(StoryOther one, StoryOther other) =>
        one.Colour != other.Colour && IsClear(one.Colour) && IsClear(other.Colour);

    private static bool IsClear(ClothingColour colour) =>
        colour is not (ClothingColour.CannotTell or ClothingColour.Mixed);

    /// <summary>Whether a word of what they are called is the same, or neither has a name.</summary>
    private static bool AreCalledAlike(StoryOther one, StoryOther other) =>
        ComparedWords.ShareOne(one.Name, other.Name) || (one.Name.Length == 0 && other.Name.Length == 0);
}
