namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;

/// <summary>One stretch in which somebody went one way, or stayed.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record MoveLeg(BoxPoint From, BoxPoint To, MoveAcross Across, MoveDepth Depth)
{
    /// <summary>Whether they stayed where they were.</summary>
    public bool IsStill => Across is MoveAcross.None && Depth is MoveDepth.None;

    /// <summary>Whether they now go the other way across than in the leg before.</summary>
    public bool IsTurnFrom(MoveLeg before) =>
        (before.Across, Across) is (MoveAcross.Left, MoveAcross.Right) or (MoveAcross.Right, MoveAcross.Left);

    /// <summary>
    /// The two as one, when the next starts where this ends and neither goes back on the other; otherwise none.
    /// </summary>
    public MoveLeg? JoinWith(MoveLeg next)
    {
        if (IsStill || next.IsStill || next.From != To || IsTurnFrom(next)) return null;
        if (Depth != next.Depth && Depth is not MoveDepth.None && next.Depth is not MoveDepth.None) return null;

        return new MoveLeg(From, next.To, Across is MoveAcross.None ? next.Across : Across,
            Depth is MoveDepth.None ? next.Depth : Depth);
    }
}
