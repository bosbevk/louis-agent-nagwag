using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Messages.Room;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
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

    private readonly Dictionary<RoomMember, IReadOnlyList<SeenPoint>> _points = [];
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
            var hasNews = false;
            foreach (var way in ways)
            {
                if (FindMember(way) is not { } member) continue;

                // With no walk the scene gets none either, since it would work one out of a box that only shivers.
                _points.Remove(member);
                if (way.Legs.LastOrDefault(leg => !leg.IsStill) is not { } walk) continue;

                _points[member] = [.. way.Points.Select(point => new SeenPoint(point.At, point.Area))];
                if (walk.To.At >= from) hasNews |= Tell(member, walk);
            }

            return hasNews ? untold.List() : null;
        }
    }

    /// <summary>Notes this walk as far as it goes another way than the person was told.</summary>
    private bool Tell(RoomMember member, MoveLeg walk)
    {
        var before = _told.GetValueOrDefault(member);
        // Who stops for a moment and goes on walks on, and isn't told of again.
        var goesOn = before is not null && !walk.IsTurnFrom(before) && walk.From.At - before.To.At < SameAgainAfter;
        var across = goesOn && walk.Across == before!.Across ? MoveAcross.None : walk.Across;
        var depth = goesOn && walk.Depth == before!.Depth ? MoveDepth.None : walk.Depth;
        _told[member] = goesOn
            ? walk with
            {
                Across = walk.Across is MoveAcross.None ? before!.Across : walk.Across,
                Depth = walk.Depth is MoveDepth.None ? before!.Depth : walk.Depth
            }
            : walk;
        if ((across, depth) is (MoveAcross.None, MoveDepth.None)) return false;

        untold.Note(member, walk.To.At, StepKind.Went, WordsOf(across, depth), mustBeTold: true);
        return true;
    }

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
    /// or more than one.
    /// </summary>
    private RoomMember? FindMember(SeenWay way)
    {
        var theirs = members.Where(member => member.Presence is Presence.Here && IsOfItsKind(member, way) &&
            member.Last.Area is { } area &&
            way.Points.Any(point => point.At == member.LastSeenAt && Overlap.AreAlike(point.Area, area))).ToList();
        return theirs is [var one] ? one : null;
    }

    private static bool IsOfItsKind(RoomMember member, SeenWay way) => way.Kind is SpottedKind.Person
        ? member.Other is null
        : member.Other is { Kind: OtherKind.Vehicle };

    /// <summary>Lets go of whoever the visit forgot.</summary>
    private void Forget()
    {
        foreach (var gone in _points.Keys.Concat(_told.Keys).Except(members).ToList())
        {
            _points.Remove(gone);
            _told.Remove(gone);
        }
    }
}
