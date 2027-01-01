using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Messages.Room;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Ways;

/// <summary>
/// Which way each of a visit went, by the person finder's boxes alone. Each walk is told once, however many photos show
/// it, and of whoever it can't tell it says nothing, which never means that they stood still.
/// </summary>
/// <param name="gate">What the visit holds while it changes.</param>
/// <param name="members">Who and what is in the visit.</param>
/// <param name="untold">What the person wasn't told of.</param>
internal sealed class VisitWays(Lock gate, IReadOnlyList<RoomMember> members, UntoldSteps untold)
{
    /// <summary>How long after a walk the same way is news again.</summary>
    private static readonly TimeSpan SameAgainAfter = TimeSpan.FromSeconds(10);

    /// <summary>The cars that drive, those no look showed too.</summary>
    public PassingCars Cars { get; } = new(members);

    private readonly Dictionary<RoomMember, IReadOnlyList<SeenPoint>> _points = [];

    /// <summary>Where the way began that each was last found in, by which it is known again.</summary>
    private readonly Dictionary<RoomMember, BoxPoint> _first = [];

    /// <summary>
    /// The last walk told of each, of whoever the visit forgot too, since they may have become another.
    /// </summary>
    private readonly Dictionary<RoomMember, MoveLeg> _told = [];

    /// <summary>The way of each who is still in the visit, for its scene. It is called with the gate held.</summary>
    public IReadOnlyDictionary<RoomMember, IReadOnlyList<SeenPoint>> Points => _points;

    /// <summary>
    /// Takes in the ways as they are known now, and gives all that is untold when somebody walked a way that is new;
    /// none when nobody did.
    /// </summary>
    /// <param name="ways">The way of each, as far as the boxes tell it.</param>
    /// <param name="from">A walk that ended before this is no news any more.</param>
    public IReadOnlyList<RoomStep>? Take(IReadOnlyList<SeenWay> ways, DateTimeOffset from)
    {
        lock (gate)
        {
            Forget();
            Cars.Take(ways);
            var hasNews = false;
            foreach (var here in members.Where(one => one.Presence is Presence.Here)) here.WayOff = "";
            foreach (var way in ways)
            {
                if (FindMember(way, ways) is not { } member)
                {
                    // One that no look showed has to be told by its boxes, for the next look may be too late for it.
                    if (Cars.Find(way) is { } car && way.Legs.Last(leg => !leg.IsStill) is var drive &&
                        drive.To.At >= from)
                        hasNews |= Tell(car, drive, way);
                    continue;
                }


                // With no walk the scene gets none either, since it would work one out of a box that only shivers.
                _points.Remove(member);
                if (way.Legs.LastOrDefault(leg => !leg.IsStill) is not { } walk) continue;

                _points[member] = [.. way.Points.Select(point => new SeenPoint(point.At, point.Area))];
                if (walk.To.At >= from) hasNews |= Tell(member, walk, way);
                member.WayOff = !way.Legs[^1].IsStill && _told.TryGetValue(member, out var told)
                    ? WordsOf(told.Across, told.Depth)
                    : "";
            }

            return DropCame() || hasNews ? untold.List() : null;
        }
    }

    /// <summary>
    /// What is untold, in which a car that drives is told of by its way alone and not also as there. It is called with
    /// the gate held.
    /// </summary>
    public IReadOnlyList<RoomStep> ListUntold()
    {
        DropCame();
        return untold.List();
    }

    /// <summary>Drops that a car came whose way the person was told or is about to be.</summary>
    private bool DropCame() => untold.Drop(step => step.Kind is StepKind.Came && Cars.FindDriving(step) is { } way &&
        _told.Values.Any(told => way.Points.Any(point => IsSame(point, told.To))));

    /// <summary>
    /// Who stands in these boxes of one photo, when and where; empty for nobody. Who it is, is only said of somebody
    /// whose way leads from where a look had them to this very box.
    /// </summary>
    /// <param name="people">Everybody the finder has in the photo.</param>
    /// <param name="ways">The way of each, as far as the boxes tell it.</param>
    /// <param name="at">When the photo was taken, in UTC.</param>
    /// <param name="tellTime">Writes a time as the person reads times.</param>
    public string TellShown(IReadOnlyList<FoundPerson> people, IReadOnlyList<SeenWay> ways, DateTimeOffset at,
        Func<DateTimeOffset, string> tellTime)
    {
        lock (gate) return ShownWords.Tell([.. people.Select(one => (FindWho(one), one.Area))], at, tellTime);

        RoomMember? FindWho(FoundPerson found) => ways.FirstOrDefault(way => way.Kind is SpottedKind.Person &&
            way.NewestAt == at && way.Newest.Area == found.Area) is { } way
            ? PickNewest([.. members.Where(one => one.Other is null && IsIn(one, way))])
            : null;
    }

    /// <summary>Notes this walk as far as it goes another way than the person was told.</summary>
    private bool Tell(RoomMember member, MoveLeg walk, SeenWay way)
    {
        // Whoever waited for a number becomes somebody else here, and their walk was told all the same.
        var before = _told.Values.Where(told => way.Points.Any(point => IsSame(point, told.To)))
            .MaxBy(told => told.To.At) ?? _told.GetValueOrDefault(member);
        if (before is not null) _told[member] = before;
        // A packet that is read late shows them where they were before the walk that was told last.
        if (before is not null && walk.To.At <= before.To.At) return false;

        // Who stops for a moment and goes on walks on, and isn't told of again.
        var goesOn = before is not null && !walk.IsTurnFrom(before) && walk.From.At - before.To.At < SameAgainAfter;
        var across = goesOn && walk.Across == before!.Across ? MoveAcross.None : walk.Across;
        // One walk is one sentence. That they also come nearer is left out when it only shows after the side was told.
        var isLate = goesOn && across is MoveAcross.None && before!.Depth is MoveDepth.None;
        var depth = isLate || (goesOn && walk.Depth == before!.Depth) ? MoveDepth.None : walk.Depth;
        _told[member] = goesOn
            ? walk with
            {
                Across = walk.Across is MoveAcross.None ? before!.Across : walk.Across,
                Depth = walk.Depth is MoveDepth.None ? before!.Depth : walk.Depth
            }
            : walk;
        if ((across, depth) is (MoveAcross.None, MoveDepth.None)) return false;

        // Nobody is told of a walk before they are told of who walked.
        var at = walk.To.At < member.HereSince ? member.HereSince : walk.To.At;
        var shown = way.Kind is SpottedKind.Vehicle ? PassingCars.FindBest(way).At : way.NewestAt;
        untold.Note(member, at, StepKind.Went, WordsOf(across, depth), mustBeTold: true, shownAt: shown);
        return true;
    }

    /// <summary>Whether both are the same one in one photo. The sides of a walk's own boxes are steadied.</summary>
    private static bool IsSame(BoxPoint one, BoxPoint other) =>
        one.At == other.At && Overlap.AreAlike(one.Area, other.Area);

    private static string WordsOf(MoveAcross across, MoveDepth depth)
    {
        var side = across switch
        {
            MoveAcross.Left => MessageText.Format(SceneMessage.ToTheLeft),
            MoveAcross.Right => MessageText.Format(SceneMessage.ToTheRight),
            _ => ""
        };
        var near = depth switch
        {
            MoveDepth.Nearer => MessageText.Format(SceneMessage.Nearer),
            MoveDepth.Further => MessageText.Format(SceneMessage.Further),
            _ => ""
        };
        return side.Length > 0 && near.Length > 0
            ? MessageText.Format(RoomMessage.And, new WithHoles(side, near))
            : side + near;
    }

    /// <summary>
    /// Whose way it is: the one who stood in its box in the very photo that showed them last. None when that is nobody,
    /// or more than one. When the finder didn't find them in that photo, it is whoever had this way until then.
    /// </summary>
    private RoomMember? FindMember(SeenWay way, IReadOnlyList<SeenWay> ways)
    {
        List<RoomMember> here = [.. members.Where(one => one.Presence is Presence.Here && IsOfItsKind(one, way))];
        var them = here.FindAll(one => IsIn(one, way));
        if (them.Count == 0)
        {
            return here.FindAll(one => _first.TryGetValue(one, out var first) && IsSame(first, way.Points[0]) &&
                !ways.Any(other => IsIn(one, other))) is [var before] ? before : null;
        }

        if (PickNewest(them) is not { } newest) return null;

        _first[newest] = way.Points[0];
        return newest;
    }

    /// <summary>
    /// Whose one way it is: of those whom different photos had in it, the one seen last. A look that can't tell who it
    /// sees makes somebody new of them. None when one photo had two in it.
    /// </summary>
    private static RoomMember? PickNewest(List<RoomMember> them) =>
        them.FindAll(one => them.TrueForAll(other => other.LastSeenAt <= one.LastSeenAt)) is [var newest]
            ? newest
            : null;

    private static bool IsIn(RoomMember member, SeenWay way) => member.Last.Area is { } area &&
        way.Points.Any(point => point.At == member.LastSeenAt && Overlap.AreAlike(point.Area, area));

    private static bool IsOfItsKind(RoomMember member, SeenWay way) => way.Kind is SpottedKind.Person
        ? member.Other is null
        : member.Other is { Kind: OtherKind.Vehicle };

    /// <summary>Lets go of the way of whoever the visit forgot.</summary>
    private void Forget()
    {
        foreach (var gone in _points.Keys.Except(members).ToList()) _points.Remove(gone);
        foreach (var gone in _first.Keys.Except(members).ToList()) _first.Remove(gone);
    }
}
