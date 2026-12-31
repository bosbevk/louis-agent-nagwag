using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes.Moves;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves;

/// <summary>Somebody's way in sentences, each worked out by the program from places and times.</summary>
/// <param name="who">Their id.</param>
/// <param name="tellTime">Writes a time as the person reads times.</param>
internal sealed class MovementWords(string who, Func<DateTimeOffset, string> tellTime)
{
    /// <summary>The sentences, the oldest first; none for whoever was in no photo.</summary>
    public IReadOnlyList<WayLine> Tell(IReadOnlyList<SeenPoint> points)
    {
        var stretches = WayStretch.Find(points);
        if (stretches.Count == 0) return [];

        List<WayLine> lines = [];
        MoveLeg? before = null;
        foreach (var (at, stretch) in stretches.Index())
        {
            var legs = MoveLegs.FindLegs(stretch.Points);
            if (at == 0) Add(TellFirst(stretch.Points[0], legs, wasAway: points[0].Area is null));
            else AddGap(stretches[at - 1].Points[^1], stretch);

            foreach (var leg in legs)
            {
                // A turn after a gap is still one, but not when it may be somebody else.
                Add(TellLeg(leg, before is not null && leg.IsTurnFrom(before)));
                if (leg.Across is not MoveAcross.None) before = leg;
            }
        }

        if (points[^1].Area is null) Add(MessageText.Format(SceneMessage.LastSeen, MomentOf(stretches[^1].Points[^1])));
        return lines;

        void Add(string words) => lines.Add(new WayLine(words, IsDoubt: false));

        void AddGap(BoxPoint last, WayStretch next)
        {
            if (next.MaybeAnother) before = null;
            var way = MessageText.Format(next.MaybeAnother ? SceneMessage.MaybeTheSame : SceneMessage.SeenAgain);
            lines.Add(new WayLine(TellWent(last, next.Points[0], way), next.MaybeAnother));
        }
    }

    /// <summary>
    /// That they came in, only when a photo before it didn't show them, and they were first at an edge and walked
    /// straight away from it.
    /// </summary>
    private string TellFirst(BoxPoint first, IReadOnlyList<MoveLeg> legs, bool wasAway)
    {
        var across = wasAway && legs.Count > 0 ? legs[0].Across : MoveAcross.None;
        var message = (first.IsAtLeft, first.IsAtRight, across) switch
        {
            (true, false, MoveAcross.Right) => SceneMessage.CameFromLeft,
            (false, true, MoveAcross.Left) => SceneMessage.CameFromRight,
            _ => SceneMessage.FirstSeen
        };
        return MessageText.Format(message, MomentOf(first));
    }

    private static string TellWay(MoveLeg leg)
    {
        SceneMessage? across = leg.Across switch
        {
            MoveAcross.Left => SceneMessage.ToTheLeft,
            MoveAcross.Right => SceneMessage.ToTheRight,
            _ => null
        };
        SceneMessage? depth = leg.Depth switch
        {
            MoveDepth.Nearer => SceneMessage.Nearer,
            MoveDepth.Further => SceneMessage.Further,
            _ => null
        };
        return string.Join(", ", new[] { across, depth }.OfType<SceneMessage>().Select(way => MessageText.Format(way)));
    }

    private string TellLeg(MoveLeg leg, bool isTurn)
    {
        // A box that shivers ends a little beside where it began, and that is still one place.
        if (leg.IsStill)
            return TellWent(leg.From, leg.To with { Area = leg.From.Area }, MessageText.Format(SceneMessage.Stood));

        var way = TellWay(leg);
        return TellWent(leg.From, leg.To, isTurn ? SceneWords.Fill(SceneMessage.Turned, way) : way);
    }

    private string TellWent(BoxPoint from, BoxPoint to, string way)
    {
        var went = new LegHoles(tellTime(from.At), tellTime(to.At), who, way, from.Percent, to.Percent);
        return MessageText.Format(SceneMessage.Went, went);
    }

    private MomentHoles MomentOf(BoxPoint point) => new(tellTime(point.At), who, point.Percent);
}
